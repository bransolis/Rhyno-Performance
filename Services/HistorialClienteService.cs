using System.Globalization;
using RhynoPerformance.Models.Entidades;
using RhynoPerformance.Models.ViewModels;
using RhynoPerformance.Repositories;

namespace RhynoPerformance.Services
{
    // Arma el perfil completo de un cliente: rutinas (actual, programadas e historial),
    // entrenamientos, mediciones y notas, con filtro por meses.
    public class HistorialClienteService
    {
        private readonly IRepository<Cliente> _clientes;
        private readonly IRepository<Entrenador> _entrenadores;
        private readonly IRepository<Ejercicio> _ejercicios;
        private readonly IRepository<NotaCliente> _notas;
        private readonly IRepository<RutinaPlantilla> _plantillas;
        private readonly IPlanRepository _planes;
        private readonly IEntrenamientoRepository _entrenamientos;
        private readonly IMedicionRepository _mediciones;

        public HistorialClienteService(IRepository<Cliente> clientes, IRepository<Entrenador> entrenadores,
            IRepository<Ejercicio> ejercicios, IRepository<NotaCliente> notas, IRepository<RutinaPlantilla> plantillas,
            IPlanRepository planes, IEntrenamientoRepository entrenamientos, IMedicionRepository mediciones)
        {
            _clientes = clientes;
            _entrenadores = entrenadores;
            _ejercicios = ejercicios;
            _notas = notas;
            _plantillas = plantillas;
            _planes = planes;
            _entrenamientos = entrenamientos;
            _mediciones = mediciones;
        }

        public PerfilClienteVM? Construir(int clienteId, string? desde, string? hasta, string rol)
        {
            var cliente = _clientes.ObtenerPorId(clienteId);
            if (cliente == null || cliente.Eliminado) return null;
            var hoy = DateTime.Today;

            var (d, h, texto) = Rango(desde, hasta);
            bool EnRango(DateTime f) => (d == null || f.Date >= d) && (h == null || f.Date <= h);

            var planes = _planes.ObtenerPorCliente(clienteId).ToList();
            var hechos = _entrenamientos.ObtenerPorCliente(clienteId).ToList();
            var plantillas = _plantillas.ObtenerTodos().ToDictionary(p => p.Id);
            var actual = planes.FirstOrDefault(p => p.Estado(hoy) == EstadoPlan.EnProgreso);
            var mediciones = _mediciones.ObtenerPorCliente(clienteId).Where(m => EnRango(m.Fecha)).ToList();

            var vm = new PerfilClienteVM
            {
                Cliente = cliente,
                Entrenador = cliente.EntrenadorId.HasValue ? _entrenadores.ObtenerPorId(cliente.EntrenadorId.Value) : null,
                PlanActual = actual,
                Proximo = planes.Where(p => p.Estado(hoy) == EstadoPlan.Programada).OrderBy(p => p.FechaInicio).FirstOrDefault(),
                Cumplimiento = actual == null ? 0 : CalculadoraCumplimiento.Porcentaje(actual, hechos, hoy),
                Racha = actual == null ? 0 : CalculadoraCumplimiento.Racha(actual, hechos, hoy),
                TotalEntrenamientos = hechos.Count,
                Desde = d?.ToString("yyyy-MM"),
                Hasta = h?.ToString("yyyy-MM"),
                DesdeFecha = d,
                HastaFecha = h,
                RangoTexto = texto,
                Mediciones = mediciones,
                Notas = _notas.Buscar(n => n.ClienteId == clienteId).OrderByDescending(n => n.Importante).ThenByDescending(n => n.Fecha).ToList(),
                Ejercicios = _ejercicios.ObtenerTodos().ToDictionary(e => e.Id),
                Entrenadores = _entrenadores.ObtenerTodos().ToDictionary(e => e.Id),
                NuevaMedicion = new Medicion { ClienteId = clienteId, Fecha = hoy },
                NuevaNota = new NotaCliente { ClienteId = clienteId },
                Rol = rol
            };

            vm.Planes = planes.Select(p => new PlanHistorialItem
            {
                Plan = p,
                Estado = p.Estado(hoy),
                Cumplimiento = CalculadoraCumplimiento.Porcentaje(p, hechos, hoy),
                SesionesHechas = hechos.Count(x => x.PlanId == p.Id),
                SemanaActual = p.SemanaActual(hoy),
                CopiadaDe = p.PlantillaId.HasValue && plantillas.TryGetValue(p.PlantillaId.Value, out var pl) ? pl.Nombre : null
            }).ToList();

            var porId = planes.ToDictionary(p => p.Id);
            vm.Entrenamientos = hechos.Where(x => EnRango(x.Fecha)).OrderByDescending(x => x.Fecha).Select(x =>
            {
                porId.TryGetValue(x.PlanId, out var p);
                var s = p?.Sesiones.FirstOrDefault(s => s.Id == x.SesionId);
                return new EntrenamientoItem
                {
                    Registro = x,
                    Plan = p?.Nombre ?? "Rutina eliminada",
                    Sesion = s?.Nombre ?? "Sesión",
                    NumeroSesion = p?.NumeroSesion(x.SesionId) ?? 0,
                    TotalEjercicios = s?.Ejercicios.Count ?? x.EjerciciosHechos.Count
                };
            }).ToList();

            if (mediciones.Count >= 2)
            {
                var (pri, ult) = (mediciones.First(), mediciones.Last());
                vm.CambioPeso = ult.PesoKg - pri.PesoKg;
                vm.CambioGrasa = ult.GrasaPct - pri.GrasaPct;
                vm.CambioMusculo = ult.MusculoPct - pri.MusculoPct;
            }
            return vm;
        }

        // "2026-10" → 1 oct 2026; hasta → último día del mes. Si vienen al revés, se intercambian.
        public static (DateTime? Desde, DateTime? Hasta, string Texto) Rango(string? desde, string? hasta)
        {
            static DateTime? Mes(string? v) =>
                DateTime.TryParseExact(v, "yyyy-MM", CultureInfo.InvariantCulture, DateTimeStyles.None, out var f) ? f : null;
            var d = Mes(desde);
            var h = Mes(hasta)?.AddMonths(1).AddDays(-1);
            if (d.HasValue && h.HasValue && d > h) (d, h) = (new DateTime(h.Value.Year, h.Value.Month, 1), d.Value.AddMonths(1).AddDays(-1));

            var cr = new CultureInfo("es-CR");
            string M(DateTime f) => f.ToString("MMM yyyy", cr).Replace(".", "");
            string texto = (d, h) switch
            {
                (null, null) => "Todo el historial",
                ({ } a, null) => $"Desde {M(a)}",
                (null, { } b) => $"Hasta {M(b)}",
                ({ } a, { } b) => a.Year == b.Year && a.Month == b.Month ? M(a) : $"{M(a)} – {M(b)}"
            };
            return (d, h, texto);
        }
    }
}
