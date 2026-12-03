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

        // semana = número de semana del plan que se quiere ver (flechas ‹ ›). Sin valor: la semana actual.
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

            // Semana que se va a mostrar: la que pidió el cliente, o la actual (siempre dentro del plan)
            int semanaPorDefecto = Math.Clamp(vm.SemanaActual, 1, plan.Semanas);
            vm.SemanaVista = Math.Clamp(semana ?? semanaPorDefecto, 1, plan.Semanas);
            vm.InicioSemanaVista = plan.FechaInicio.Date.AddDays((vm.SemanaVista - 1) * 7);
            bool esSemanaActual = vm.SemanaVista == vm.SemanaActual;

            foreach (var s in plan.Sesiones)
            {
                int desfase = ((int)s.Dia - (int)vm.InicioSemanaVista.DayOfWeek + 7) % 7;
                var fecha = vm.InicioSemanaVista.AddDays(desfase);
                bool hecho = hechos.Any(h => h.SesionId == s.Id && h.Fecha.Date == fecha);
                string estado = hecho ? "hecho"
                    : fecha == hoy ? "hoy"
                    : fecha < hoy ? "perdido"
                    : esSemanaActual ? "pendiente"
                    : "proxima";
                vm.Semana.Add(new SesionSemanaItem { Sesion = s, Fecha = fecha, Estado = estado });
            }
            vm.Semana = vm.Semana.OrderBy(it => it.Fecha).ToList();

            bool planEnCurso = vm.SemanaActual >= 1 && vm.SemanaActual <= plan.Semanas;
            vm.Hoy = planEnCurso ? plan.SesionesDelDia(hoy.DayOfWeek).FirstOrDefault() : null;
            vm.HoyHecho = vm.Hoy != null && hechos.Any(h => h.SesionId == vm.Hoy.Id && h.Fecha.Date == hoy);

            // Próxima sesión después de hoy (puede ser la otra semana)
            for (int i = 1; i <= 7 && vm.Proxima == null; i++)
            {
                var d = hoy.AddDays(i);
                if (d > plan.FechaFin) break;
                var s = plan.SesionesDelDia(d.DayOfWeek).FirstOrDefault();
                if (s != null) vm.Proxima = new SesionSemanaItem { Sesion = s, Fecha = d };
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

        public IActionResult Sesion(int id)
        {
            var plan = _planes.ObtenerActivoPorCliente(UsuarioDemo.ClienteId);
            var sesion = plan?.Sesiones.FirstOrDefault(s => s.Id == id);
            if (plan == null || sesion == null) return NotFound();

            var hoy = DateTime.Today;
            int semana = plan.SemanaActual(hoy);
            return View(new SesionEntrenamientoVM
            {
                Plan = plan,
                Sesion = sesion,
                Ejercicios = _ejercicios.ObtenerTodos().ToDictionary(e => e.Id),
                Registro = _entrenamientos.ObtenerDelDia(UsuarioDemo.ClienteId, id, hoy),
                EsHoy = sesion.Dia == hoy.DayOfWeek && semana >= 1 && semana <= plan.Semanas
            });
        }

        // Guarda la sesión de HOY. Se puede volver a guardar si marca más ejercicios.
        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult Completar(int id, List<int>? hechos)
        {
            var hoy = DateTime.Today;
            var plan = _planes.ObtenerActivoPorCliente(UsuarioDemo.ClienteId);
            var sesion = plan?.Sesiones.FirstOrDefault(s => s.Id == id);
            if (plan == null || sesion == null) return NotFound();

            int semana = plan.SemanaActual(hoy);
            if (sesion.Dia != hoy.DayOfWeek || semana < 1 || semana > plan.Semanas)
            {
                TempData["Error"] = "Solo puede registrar la sesión que le toca hoy.";
                return RedirectToAction(nameof(Sesion), new { id });
            }

            // Solo se aceptan ejercicios que pertenecen a esta sesión
            var validos = (hechos ?? new()).Where(h => sesion.Ejercicios.Any(e => e.Id == h)).Distinct().ToList();
            if (!validos.Any())
            {
                TempData["Error"] = "Marque al menos un ejercicio.";
                return RedirectToAction(nameof(Sesion), new { id });
            }

            var registro = _entrenamientos.ObtenerDelDia(UsuarioDemo.ClienteId, id, hoy);
            if (registro == null)
                _entrenamientos.Agregar(new EntrenamientoCompletado
                {
                    ClienteId = UsuarioDemo.ClienteId, PlanId = plan.Id, SesionId = id, Fecha = hoy, EjerciciosHechos = validos
                });
            else
            {
                registro.EjerciciosHechos = validos;
                _entrenamientos.Actualizar(registro);
            }

            TempData["Exito"] = validos.Count == sesion.Ejercicios.Count
                ? "¡Entrenamiento completado! 💪"
                : $"Guardado: {validos.Count} de {sesion.Ejercicios.Count} ejercicios.";
            return RedirectToAction("Index", "Plan");
        }
    }

    [Area("Miembro")]
    public class ProgresoController : Controller
    {
        private readonly ClienteResumenService _resumen;
        private readonly IEntrenamientoRepository _entrenamientos;

        public ProgresoController(ClienteResumenService resumen, IEntrenamientoRepository entrenamientos)
        {
            _resumen = resumen;
            _entrenamientos = entrenamientos;
        }

        public IActionResult Index()
        {
            var r = _resumen.Construir(UsuarioDemo.ClienteId)!;
            var hechos = _entrenamientos.ObtenerPorCliente(UsuarioDemo.ClienteId).ToList();
            var hoy = DateTime.Today;

            var vm = new ProgresoVM
            {
                Cliente = r.Cliente,
                Mediciones = r.Mediciones,
                Cumplimiento = r.Cumplimiento,
                Racha = r.Racha,
                TotalEntrenamientos = hechos.Count
            };

            // Calendario de las últimas 5 semanas (de lunes a domingo)
            var lunesActual = hoy.AddDays(-(((int)hoy.DayOfWeek + 6) % 7));
            var plan = r.Plan;
            for (var d = lunesActual.AddDays(-28); d < lunesActual.AddDays(7); d = d.AddDays(1))
            {
                bool entreno = hechos.Any(h => h.Fecha.Date == d);
                bool tocaba = plan != null && d >= plan.FechaInicio && d <= plan.FechaFin && plan.SesionesDelDia(d.DayOfWeek).Any();
                string clase = entreno ? "done" : tocaba && d < hoy ? "miss" : tocaba ? "plan" : "";
                if (d == hoy) clase += " today";
                vm.Calendario.Add(new DiaCalendario { Fecha = d, Clase = clase });
            }
            return View(vm);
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
