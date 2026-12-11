using Microsoft.AspNetCore.Mvc;
using RhynoPerformance.Models.Entidades;
using RhynoPerformance.Models.ViewModels;
using RhynoPerformance.Repositories;
using RhynoPerformance.Services;

namespace RhynoPerformance.Areas.Admin.Controllers
{
    // Reportes generales del gimnasio: tabla de todos los clientes con su avance en un periodo,
    // descargas para Excel (CSV) y versión imprimible para PDF.
    // Cuando Identity tenga roles, activar: [Authorize(Roles = "Administrador")]
    [Area("Admin")]
    public class ReportesController : Controller
    {
        private readonly IRepository<Cliente> _clientes;
        private readonly IRepository<Entrenador> _entrenadores;
        private readonly HistorialClienteService _historial;

        public ReportesController(IRepository<Cliente> clientes, IRepository<Entrenador> entrenadores, HistorialClienteService historial)
        {
            _clientes = clientes;
            _entrenadores = entrenadores;
            _historial = historial;
        }

        public IActionResult Index(string? desde, string? hasta, int? entrenadorId) => View(Construir(desde, hasta, entrenadorId).vm);

        public IActionResult Imprimir(string? desde, string? hasta, int? entrenadorId) => View(Construir(desde, hasta, entrenadorId).vm);

        // tipo: clientes | entrenamientos | mediciones | historial
        public IActionResult Descargar(string tipo, string? desde, string? hasta, int? entrenadorId)
        {
            var (vm, perfiles) = Construir(desde, hasta, entrenadorId);
            string sufijo = vm.Desde == null && vm.Hasta == null ? "todo" : $"{vm.Desde ?? "inicio"}_{vm.Hasta ?? "hoy"}";
            return tipo switch
            {
                "entrenamientos" => File(Exportador.Entrenamientos(perfiles.SelectMany(p => p.Entrenamientos.Select(e => (p.Cliente, e))).OrderByDescending(x => x.e.Registro.Fecha)),
                    "text/csv", $"entrenamientos-{sufijo}.csv"),
                "mediciones" => File(Exportador.Mediciones(perfiles.SelectMany(p => p.Mediciones.Select(m => (p.Cliente, m))).OrderBy(x => x.Cliente.NombreCompleto).ThenBy(x => x.m.Fecha)),
                    "text/csv", $"mediciones-{sufijo}.csv"),
                _ => File(Exportador.ResumenClientes(vm), "text/csv", $"clientes-{sufijo}.csv")
            };
        }

        private (ReportesVM vm, List<PerfilClienteVM> perfiles) Construir(string? desde, string? hasta, int? entrenadorId)
        {
            var (d, h, texto) = HistorialClienteService.Rango(desde, hasta);
            var clientes = _clientes.Buscar(c => !c.Eliminado && (entrenadorId == null || c.EntrenadorId == entrenadorId))
                .OrderBy(c => c.NombreCompleto).ToList();
            var entrenadores = _entrenadores.ObtenerTodos().Where(e => !e.Eliminado).ToList();
            var nombres = entrenadores.ToDictionary(e => e.Id, e => e.NombreCompleto);

            var perfiles = clientes.Select(c => _historial.Construir(c.Id, desde, hasta, "Admin")).OfType<PerfilClienteVM>().ToList();
            var vm = new ReportesVM
            {
                Desde = d?.ToString("yyyy-MM"),
                Hasta = h?.ToString("yyyy-MM"),
                RangoTexto = texto,
                EntrenadorId = entrenadorId,
                EntrenadoresLista = entrenadores,
                Filas = perfiles.Select(p => new ReporteFilaVM
                {
                    Cliente = p.Cliente,
                    Entrenador = p.Cliente.EntrenadorId is int eid && nombres.TryGetValue(eid, out var n) ? n : "—",
                    RutinaActual = p.PlanActual?.Nombre,
                    Entrenamientos = p.Entrenamientos.Count,
                    Cumplimiento = p.Cumplimiento,
                    Primera = p.Mediciones.OrderBy(m => m.Fecha).FirstOrDefault(),
                    Ultima = p.Mediciones.OrderBy(m => m.Fecha).LastOrDefault()
                }).ToList(),
                ClientesActivos = clientes.Count(c => c.Estado == EstadoCliente.Activo),
                NuevosClientes = clientes.Count(c => (d == null || c.FechaIngreso >= d) && (h == null || c.FechaIngreso <= h))
            };
            var conPlan = vm.Filas.Where(f => f.RutinaActual != null).ToList();
            vm.CumplimientoPromedio = conPlan.Count == 0 ? 0 : (int)Math.Round(conPlan.Average(f => f.Cumplimiento));

            // Entrenamientos por mes (últimos 6 meses del periodo)
            var fin = h ?? DateTime.Today;
            var cr = new System.Globalization.CultureInfo("es-CR");
            var todos = perfiles.SelectMany(p => p.Entrenamientos).Select(e => e.Registro.Fecha).ToList();
            for (int i = 5; i >= 0; i--)
            {
                var mes = new DateTime(fin.Year, fin.Month, 1).AddMonths(-i);
                if (d.HasValue && mes < new DateTime(d.Value.Year, d.Value.Month, 1)) continue;
                vm.PorMes.Add((mes.ToString("MMM yy", cr).Replace(".", ""), todos.Count(f => f.Year == mes.Year && f.Month == mes.Month)));
            }
            return (vm, perfiles);
        }
    }
}
