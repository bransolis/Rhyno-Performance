using Microsoft.AspNetCore.Mvc;
using RhynoPerformance.Models.Entidades;
using RhynoPerformance.Models.ViewModels;
using RhynoPerformance.Repositories;
using RhynoPerformance.Repositories.Memoria;
using RhynoPerformance.Services;

namespace RhynoPerformance.Areas.Miembro.Controllers
{
    // Módulo del cliente: solo ve SU propia información.
    // Cuando Identity tenga roles, activar: [Authorize(Roles = "Cliente")]
    // y cambiar UsuarioDemo.ClienteId por el Id del usuario conectado.

    // /Miembro lleva directo a "Mi plan"
    [Area("Miembro")]
    public class DashboardController : Controller
    {
        public IActionResult Index() => RedirectToAction("Index", "Plan");
    }

    [Area("Miembro")]
    public class PlanController : Controller
    {
        private readonly IRepository<Cliente> _clientes;
        private readonly IRepository<Entrenador> _entrenadores;
        private readonly IPlanRepository _planes;
        private readonly IEntrenamientoRepository _entrenamientos;

        public PlanController(IRepository<Cliente> clientes, IRepository<Entrenador> entrenadores,
            IPlanRepository planes, IEntrenamientoRepository entrenamientos)
        {
            _clientes = clientes;
            _entrenadores = entrenadores;
            _planes = planes;
            _entrenamientos = entrenamientos;
        }

        // semana = semana del plan que se quiere ver (flechas ‹ ›). Sin valor: la semana actual.
        // Las sesiones no tienen día fijo: cada semana el cliente hace Sesión 1, 2, 3... cuando pueda.
        public IActionResult Index(int? semana)
        {
            var cliente = _clientes.ObtenerPorId(UsuarioDemo.ClienteId)!;
            var hoy = DateTime.Today;
            var vm = new MiPlanVM
            {
                Cliente = cliente,
                Entrenador = cliente.EntrenadorId.HasValue ? _entrenadores.ObtenerPorId(cliente.EntrenadorId.Value) : null,
                Plan = _planes.ObtenerActivoPorCliente(cliente.Id)
            };
            if (vm.Plan == null) return View(vm);

            var plan = vm.Plan;
            var hechos = _entrenamientos.ObtenerPorCliente(cliente.Id).Where(h => h.PlanId == plan.Id).ToList();
            vm.SemanaActual = plan.SemanaActual(hoy);
            vm.Cumplimiento = CalculadoraCumplimiento.Porcentaje(plan, hechos, hoy);
            vm.Racha = CalculadoraCumplimiento.Racha(plan, hechos, hoy);

            int semanaPorDefecto = Math.Clamp(vm.SemanaActual, 1, plan.Semanas);
            vm.SemanaVista = Math.Clamp(semana ?? semanaPorDefecto, 1, plan.Semanas);
            vm.InicioSemanaVista = plan.InicioSemana(vm.SemanaVista);

            for (int i = 0; i < plan.Sesiones.Count; i++)
            {
                var s = plan.Sesiones[i];
                var registro = hechos.FirstOrDefault(h => h.SesionId == s.Id && h.Semana == vm.SemanaVista);
                string estado = registro != null ? "hecha"
                    : vm.SemanaVista < vm.SemanaActual ? "no-hecha"
                    : vm.SemanaVista > vm.SemanaActual ? "proxima"
                    : "pendiente";
                vm.Sesiones.Add(new SesionSemanaItem { Sesion = s, Numero = i + 1, Registro = registro, Estado = estado });
            }

            // La siguiente es la primera que falta de la semana actual
            if (vm.EsSemanaActual)
            {
                vm.Siguiente = vm.Sesiones.FirstOrDefault(s => s.Registro == null);
                if (vm.Siguiente != null) vm.Siguiente.Estado = "siguiente";
            }
            return View(vm);
        }
    }

    [Area("Miembro")]
    public class EntrenamientoController : Controller
    {
        private readonly IPlanRepository _planes;
        private readonly IRepository<Ejercicio> _ejercicios;
        private readonly IEntrenamientoRepository _entrenamientos;

        public EntrenamientoController(IPlanRepository planes, IRepository<Ejercicio> ejercicios, IEntrenamientoRepository entrenamientos)
        {
            _planes = planes;
            _ejercicios = ejercicios;
            _entrenamientos = entrenamientos;
        }

        public IActionResult Index() => RedirectToAction("Index", "Plan");

        // Detalle de una sesión en una semana: ejercicios, videos y la nota del cliente
        public IActionResult Sesion(int id, int? semana)
        {
            var vm = Construir(id, semana);
            return vm == null ? NotFound() : View(vm);
        }

        // Modo entrenamiento: contador de repeticiones, descansos y videos. Solo en la semana actual.
        public IActionResult Activo(int id)
        {
            var vm = Construir(id, null);
            if (vm == null) return NotFound();
            if (!vm.PuedeEntrenar)
            {
                TempData["Error"] = "Solo puede entrenar las sesiones de la semana actual de su plan.";
                return RedirectToAction(nameof(Sesion), new { id });
            }
            return View(vm);
        }

        // Guarda la sesión en la semana actual. Si ya la había hecho esta semana, se actualiza.
        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult Completar(int id, List<int>? hechos, string? sensacion, string? nota, int duracionSeg, int totalRepeticiones)
        {
            var hoy = DateTime.Today;
            var plan = _planes.ObtenerActivoPorCliente(UsuarioDemo.ClienteId);
            var sesion = plan?.Sesiones.FirstOrDefault(s => s.Id == id);
            if (plan == null || sesion == null) return NotFound();

            int semana = plan.SemanaActual(hoy);
            if (semana < 1 || semana > plan.Semanas)
            {
                TempData["Error"] = "Su plan no está en curso.";
                return RedirectToAction("Index", "Plan");
            }

            // Solo se aceptan ejercicios que pertenecen a esta sesión
            var validos = (hechos ?? new()).Where(h => sesion.Ejercicios.Any(e => e.Id == h)).Distinct().ToList();
            if (!validos.Any())
            {
                TempData["Error"] = "Marque al menos un ejercicio.";
                return RedirectToAction(nameof(Activo), new { id });
            }

            var registro = _entrenamientos.ObtenerDeSemana(UsuarioDemo.ClienteId, plan.Id, id, semana);
            bool nuevo = registro == null;
            registro ??= new EntrenamientoCompletado { ClienteId = UsuarioDemo.ClienteId, PlanId = plan.Id, SesionId = id, Semana = semana };
            registro.Fecha = hoy;
            registro.EjerciciosHechos = validos;
            registro.Sensacion = EntrenamientoCompletado.Sensaciones.Contains(sensacion) ? sensacion : null;
            registro.Nota = Recortar(nota);
            registro.DuracionSeg = Math.Clamp(duracionSeg, 0, 6 * 3600);
            registro.TotalRepeticiones = Math.Clamp(totalRepeticiones, 0, 10000);
            if (nuevo) _entrenamientos.Agregar(registro); else _entrenamientos.Actualizar(registro);

            TempData["Exito"] = validos.Count == sesion.Ejercicios.Count
                ? $"¡Sesión {plan.NumeroSesion(id)} completada! 💪"
                : $"Guardado: {validos.Count} de {sesion.Ejercicios.Count} ejercicios.";
            return RedirectToAction("Index", "Plan");
        }

        // El cliente puede escribir o cambiar la nota de cualquier sesión que ya hizo
        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult GuardarNota(int registroId, string? sensacion, string? nota)
        {
            var registro = _entrenamientos.ObtenerPorId(registroId);
            if (registro == null || registro.ClienteId != UsuarioDemo.ClienteId) return NotFound();
            registro.Sensacion = EntrenamientoCompletado.Sensaciones.Contains(sensacion) ? sensacion : registro.Sensacion;
            registro.Nota = Recortar(nota);
            _entrenamientos.Actualizar(registro);
            TempData["Exito"] = "Nota guardada.";
            return RedirectToAction(nameof(Sesion), new { id = registro.SesionId, semana = registro.Semana });
        }

        private SesionEntrenamientoVM? Construir(int id, int? semana)
        {
            var plan = _planes.ObtenerActivoPorCliente(UsuarioDemo.ClienteId);
            var sesion = plan?.Sesiones.FirstOrDefault(s => s.Id == id);
            if (plan == null || sesion == null) return null;

            int actual = plan.SemanaActual(DateTime.Today);
            int vista = Math.Clamp(semana ?? actual, 1, plan.Semanas);
            return new SesionEntrenamientoVM
            {
                Plan = plan,
                Sesion = sesion,
                Numero = plan.NumeroSesion(id),
                Semana = vista,
                SemanaActual = actual,
                Ejercicios = _ejercicios.ObtenerTodos().ToDictionary(e => e.Id),
                Registro = _entrenamientos.ObtenerDeSemana(UsuarioDemo.ClienteId, plan.Id, id, vista)
            };
        }

        private static string? Recortar(string? texto)
        {
            texto = texto?.Trim();
            return string.IsNullOrEmpty(texto) ? null : texto.Length > 500 ? texto[..500] : texto;
        }
    }

    [Area("Miembro")]
    public class ProgresoController : Controller
    {
        private readonly HistorialClienteService _historial;
        private readonly IEntrenamientoRepository _entrenamientos;

        public ProgresoController(HistorialClienteService historial, IEntrenamientoRepository entrenamientos)
        {
            _historial = historial;
            _entrenamientos = entrenamientos;
        }

        // desde / hasta = meses "yyyy-MM" (ej.: de octubre a hoy)
        public IActionResult Index(string? desde, string? hasta)
        {
            var r = _historial.Construir(UsuarioDemo.ClienteId, desde, hasta, "Miembro")!;
            var hechos = _entrenamientos.ObtenerPorCliente(UsuarioDemo.ClienteId).ToList();
            var hoy = DateTime.Today;

            var vm = new ProgresoVM
            {
                Cliente = r.Cliente,
                Mediciones = r.Mediciones.OrderBy(m => m.Fecha).ToList(),
                Cumplimiento = r.Cumplimiento,
                Racha = r.Racha,
                TotalEntrenamientos = hechos.Count,
                Desde = r.Desde,
                Hasta = r.Hasta,
                RangoTexto = r.RangoTexto,
                EntrenamientosPeriodo = r.Entrenamientos.Count,
                CambioPeso = r.CambioPeso,
                CambioGrasa = r.CambioGrasa,
                CambioMusculo = r.CambioMusculo
            };

            // Calendario de las últimas 5 semanas (de lunes a domingo)
            var lunesActual = hoy.AddDays(-(((int)hoy.DayOfWeek + 6) % 7));
            var plan = r.PlanActual;
            for (var d = lunesActual.AddDays(-28); d < lunesActual.AddDays(7); d = d.AddDays(1))
            {
                // Sin días fijos: el calendario solo marca los días que entrenó
                bool entreno = hechos.Any(h => h.Fecha.Date == d);
                bool enPlan = plan != null && d >= plan.FechaInicio && d <= plan.FechaFin;
                string clase = entreno ? "done" : enPlan && d > hoy ? "plan" : "";
                if (d == hoy) clase += " today";
                vm.Calendario.Add(new DiaCalendario { Fecha = d, Clase = clase });
            }
            return View(vm);
        }

        // Página imprimible de su avance → "Descargar PDF"
        public IActionResult Reporte(string? desde, string? hasta)
        {
            var vm = _historial.Construir(UsuarioDemo.ClienteId, desde, hasta, "Miembro");
            return vm == null ? NotFound() : View("~/Views/Shared/ReporteCliente.cshtml", vm);
        }
    }

    // Mis rutinas: la actual (con botón para empezar), las programadas y las anteriores
    [Area("Miembro")]
    public class RutinasController : Controller
    {
        private readonly HistorialClienteService _historial;
        private readonly IPlanRepository _planes;
        private readonly IRepository<Ejercicio> _ejercicios;
        private readonly IEntrenamientoRepository _entrenamientos;

        public RutinasController(HistorialClienteService historial, IPlanRepository planes, IRepository<Ejercicio> ejercicios, IEntrenamientoRepository entrenamientos)
        {
            _historial = historial;
            _planes = planes;
            _ejercicios = ejercicios;
            _entrenamientos = entrenamientos;
        }

        public IActionResult Index()
        {
            var p = _historial.Construir(UsuarioDemo.ClienteId, null, null, "Miembro")!;
            return View(new MisRutinasVM
            {
                Entrenador = p.Entrenador?.Nombre,
                Actual = p.Planes.FirstOrDefault(x => x.Estado == EstadoPlan.EnProgreso),
                Proximas = p.Planes.Where(x => x.Estado == EstadoPlan.Programada).OrderBy(x => x.Plan.FechaInicio).ToList(),
                Anteriores = p.Planes.Where(x => x.Estado is EstadoPlan.Completada or EstadoPlan.Reemplazada).OrderByDescending(x => x.Plan.FechaFin).ToList()
            });
        }

        // Ver una rutina (solo lectura): sesiones, ejercicios y cuántas veces hizo cada sesión
        public IActionResult Ver(int id)
        {
            var plan = _planes.ObtenerPorId(id);
            if (plan == null || plan.ClienteId != UsuarioDemo.ClienteId) return NotFound();
            ViewBag.Ejercicios = _ejercicios.ObtenerTodos().ToDictionary(e => e.Id);
            ViewBag.Hechas = _entrenamientos.ObtenerPorCliente(plan.ClienteId).Where(h => h.PlanId == plan.Id)
                .GroupBy(h => h.SesionId).ToDictionary(g => g.Key, g => g.Count());
            return View(plan);
        }
    }

    [Area("Miembro")]
    public class PerfilController : Controller
    {
        private readonly ClienteResumenService _resumen;

        public PerfilController(ClienteResumenService resumen) => _resumen = resumen;

        public IActionResult Index() => View(_resumen.Construir(UsuarioDemo.ClienteId));
    }
}
