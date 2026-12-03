using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using RhynoPerformance.Models.Entidades;
using RhynoPerformance.Models.ViewModels;
using RhynoPerformance.Repositories;
using RhynoPerformance.Services;

namespace RhynoPerformance.Areas.Coach.Controllers
{
    // Módulo del entrenador. Solo ve y modifica a SUS clientes (validado en el servidor).
    // Cuando Identity tenga roles, activar: [Authorize(Roles = "Entrenador")]
    // y cambiar UsuarioDemo.EntrenadorId por el Id del usuario conectado.

    [Area("Coach")]
    public class DashboardController : Controller
    {
        private readonly IRepository<Cliente> _clientes;
        private readonly IRepository<Entrenador> _entrenadores;
        private readonly IPlanRepository _planes;
        private readonly IEntrenamientoRepository _entrenamientos;

        public DashboardController(IRepository<Cliente> clientes, IRepository<Entrenador> entrenadores,
            IPlanRepository planes, IEntrenamientoRepository entrenamientos)
        {
            _clientes = clientes;
            _entrenadores = entrenadores;
            _planes = planes;
            _entrenamientos = entrenamientos;
        }

        public IActionResult Index()
        {
            var yo = _entrenadores.ObtenerPorId(UsuarioDemo.EntrenadorId)!;
            var hoy = DateTime.Today;
            var misClientes = _clientes.Buscar(c => !c.Eliminado && c.EntrenadorId == yo.Id && c.Estado != EstadoCliente.Inactivo).ToList();

            var vm = new CoachDashboardVM { Entrenador = yo, MisClientes = misClientes.Count };
            var porcentajes = new List<int>();

            foreach (var c in misClientes)
            {
                var plan = _planes.ObtenerActivoPorCliente(c.Id);
                if (plan == null) { vm.ClientesSinPlan.Add(c); continue; }

                var hechos = _entrenamientos.ObtenerPorCliente(c.Id).ToList();
                porcentajes.Add(CalculadoraCumplimiento.Porcentaje(plan, hechos, hoy));

                int semana = plan.SemanaActual(hoy);
                if (semana >= 1 && semana <= plan.Semanas)
                    foreach (var s in plan.SesionesDelDia(hoy.DayOfWeek))
                        vm.Hoy.Add((c, s, hechos.Any(h => h.SesionId == s.Id && h.Fecha.Date == hoy)));

                if (plan.FechaFin >= hoy && (plan.FechaFin - hoy).TotalDays <= 14)
                    vm.PorTerminar.Add((c, plan));
            }

            vm.SinPlan = vm.ClientesSinPlan.Count;
            vm.SesionesHoy = vm.Hoy.Count;
            vm.CumplimientoPromedio = porcentajes.Any() ? (int)porcentajes.Average() : 0;
            return View(vm);
        }
    }

    [Area("Coach")]
    public class ClientesController : Controller
    {
        private readonly IRepository<Cliente> _clientes;
        private readonly IPlanRepository _planes;
        private readonly IEntrenamientoRepository _entrenamientos;
        private readonly IMedicionRepository _mediciones;
        private readonly ClienteResumenService _resumen;

        public ClientesController(IRepository<Cliente> clientes, IPlanRepository planes,
            IEntrenamientoRepository entrenamientos, IMedicionRepository mediciones, ClienteResumenService resumen)
        {
            _clientes = clientes;
            _planes = planes;
            _entrenamientos = entrenamientos;
            _mediciones = mediciones;
            _resumen = resumen;
        }

        public IActionResult Index(string? q)
        {
            var hoy = DateTime.Today;
            var lista = _clientes.Buscar(c => !c.Eliminado && c.EntrenadorId == UsuarioDemo.EntrenadorId);
            if (!string.IsNullOrWhiteSpace(q))
                lista = lista.Where(c => c.NombreCompleto.Contains(q.Trim(), StringComparison.OrdinalIgnoreCase));

            var filas = lista.OrderBy(c => c.Estado).ThenBy(c => c.Nombre).Select(c =>
            {
                var plan = _planes.ObtenerActivoPorCliente(c.Id);
                return new CoachClienteFilaVM
                {
                    Cliente = c,
                    Plan = plan,
                    Cumplimiento = plan == null ? 0 : CalculadoraCumplimiento.Porcentaje(plan, _entrenamientos.ObtenerPorCliente(c.Id), hoy),
                    UltimaMedicion = _mediciones.ObtenerPorCliente(c.Id).LastOrDefault()
                };
            }).ToList();

            ViewBag.Q = q;
            return View(filas);
        }

        public IActionResult Detalle(int id)
        {
            if (MiCliente(id) == null) return NotFound();
            return View(_resumen.Construir(id));
        }

        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult AgregarMedicion(int id, [Bind(Prefix = "NuevaMedicion")] Medicion medicion)
        {
            if (MiCliente(id) == null) return NotFound();
            if (medicion.Fecha.Date > DateTime.Today)
                ModelState.AddModelError("NuevaMedicion.Fecha", "La fecha no puede ser futura.");

            if (!ModelState.IsValid)
            {
                var vm = _resumen.Construir(id)!;
                vm.NuevaMedicion = medicion;
                return View(nameof(Detalle), vm);
            }

            medicion.ClienteId = id;
            medicion.EntrenadorId = UsuarioDemo.EntrenadorId;
            _mediciones.Agregar(medicion);
            TempData["Exito"] = "Medición registrada.";
            return RedirectToAction(nameof(Detalle), new { id });
        }

        public IActionResult Editar(int id)
        {
            var c = MiCliente(id);
            if (c == null) return NotFound();
            return View(new ClienteCoachEditarVM
            {
                Id = c.Id, NombreCompleto = c.NombreCompleto, Correo = c.Correo,
                Telefono = c.Telefono, Objetivo = c.Objetivo, Observaciones = c.Observaciones
            });
        }

        // El entrenador NO cambia membresía, estado ni entrenador asignado: eso es del Admin.
        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult Editar(int id, ClienteCoachEditarVM vm)
        {
            var c = MiCliente(id);
            if (c == null) return NotFound();
            if (!ModelState.IsValid)
            {
                vm.NombreCompleto = c.NombreCompleto;
                return View(vm);
            }
            c.Correo = vm.Correo;
            c.Telefono = vm.Telefono;
            c.Objetivo = vm.Objetivo;
            c.Observaciones = vm.Observaciones;
            _clientes.Actualizar(c);
            TempData["Exito"] = "Datos actualizados.";
            return RedirectToAction(nameof(Detalle), new { id });
        }

        private Cliente? MiCliente(int id)
        {
            var c = _clientes.ObtenerPorId(id);
            return c != null && !c.Eliminado && c.EntrenadorId == UsuarioDemo.EntrenadorId ? c : null;
        }
    }

    [Area("Coach")]
    public class RutinasController : Controller
    {
        private readonly IPlanRepository _planes;
        private readonly IRepository<Cliente> _clientes;
        private readonly IRepository<Ejercicio> _ejercicios;
        private readonly IEntrenamientoRepository _entrenamientos;

        public RutinasController(IPlanRepository planes, IRepository<Cliente> clientes,
            IRepository<Ejercicio> ejercicios, IEntrenamientoRepository entrenamientos)
        {
            _planes = planes;
            _clientes = clientes;
            _ejercicios = ejercicios;
            _entrenamientos = entrenamientos;
        }

        public IActionResult Index()
        {
            var planes = _planes.ObtenerPorEntrenador(UsuarioDemo.EntrenadorId)
                                .OrderByDescending(p => p.Activo).ThenByDescending(p => p.FechaInicio).ToList();
            ViewBag.Clientes = _clientes.ObtenerTodos().ToDictionary(c => c.Id);
            ViewBag.Cumplimiento = planes.ToDictionary(p => p.Id,
                p => CalculadoraCumplimiento.Porcentaje(p, _entrenamientos.ObtenerPorCliente(p.ClienteId), DateTime.Today));
            return View(planes);
        }

        public IActionResult Crear(int? clienteId)
        {
            CargarClientes();
            return View(new PlanCrearVM { ClienteId = clienteId ?? 0, FechaInicio = ProximoLunes() });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult Crear(PlanCrearVM vm)
        {
            var cliente = _clientes.ObtenerPorId(vm.ClienteId);
            if (cliente == null || cliente.Eliminado || cliente.EntrenadorId != UsuarioDemo.EntrenadorId)
                ModelState.AddModelError(nameof(vm.ClienteId), "Seleccione uno de sus clientes.");
            if (vm.FechaInicio.Date < DateTime.Today.AddDays(-30))
                ModelState.AddModelError(nameof(vm.FechaInicio), "La fecha de inicio es demasiado antigua.");

            if (!ModelState.IsValid)
            {
                CargarClientes();
                return View(vm);
            }

            var plan = new PlanEntrenamiento
            {
                ClienteId = vm.ClienteId, EntrenadorId = UsuarioDemo.EntrenadorId, Nombre = vm.Nombre,
                Objetivo = vm.Objetivo, FechaInicio = vm.FechaInicio.Date, Semanas = vm.Semanas, Activo = true
            };
            _planes.Agregar(plan);
            TempData["Exito"] = "Plan creado. Ahora agregue las sesiones y sus ejercicios.";
            return RedirectToAction(nameof(Editar), new { id = plan.Id });
        }

        public IActionResult Editar(int id)
        {
            var plan = MiPlan(id);
            return plan == null ? NotFound() : View(ConstruirVM(plan));
        }

        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult GuardarDatos(int id, string nombre, string? objetivo, DateTime fechaInicio, int semanas)
        {
            var plan = MiPlan(id);
            if (plan == null) return NotFound();
            if (string.IsNullOrWhiteSpace(nombre) || semanas < 1 || semanas > 52)
            {
                TempData["Error"] = "Revise el nombre y la duración (1 a 52 semanas).";
                return RedirectToAction(nameof(Editar), new { id });
            }
            plan.Nombre = nombre.Trim();
            plan.Objetivo = objetivo;
            plan.FechaInicio = fechaInicio.Date;
            plan.Semanas = semanas;
            _planes.Actualizar(plan);
            TempData["Exito"] = "Datos del plan guardados.";
            return RedirectToAction(nameof(Editar), new { id });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult AgregarSesion(int id, string nombre, DayOfWeek dia)
        {
            var plan = MiPlan(id);
            if (plan == null) return NotFound();
            if (string.IsNullOrWhiteSpace(nombre))
            {
                TempData["Error"] = "Escriba el nombre de la sesión (ej.: Pecho y tríceps).";
                return RedirectToAction(nameof(Editar), new { id });
            }
            if (plan.Sesiones.Any(s => s.Dia == dia))
            {
                TempData["Error"] = $"Ya hay una sesión el {Formato.Dia(dia).ToLower()}.";
                return RedirectToAction(nameof(Editar), new { id });
            }

            // Siguiente letra libre: A, B, C...
            var usadas = plan.Sesiones.Select(s => s.Codigo).ToHashSet();
            var codigo = Enumerable.Range('A', 26).Select(c => ((char)c).ToString()).First(c => !usadas.Contains(c));

            _planes.AgregarSesion(id, new Sesion { Codigo = codigo, Nombre = nombre.Trim(), Dia = dia });
            return RedirectToAction(nameof(Editar), new { id });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult EliminarSesion(int id, int sesionId)
        {
            if (MiPlan(id) == null) return NotFound();
            _planes.EliminarSesion(id, sesionId);
            TempData["Exito"] = "Sesión eliminada.";
            return RedirectToAction(nameof(Editar), new { id });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult AgregarEjercicio(int id, int sesionId, int ejercicioId, int series, string? repeticiones, decimal? pesoKg, int descansoSeg = 60)
        {
            if (MiPlan(id) == null) return NotFound();
            if (_ejercicios.ObtenerPorId(ejercicioId) is not { Eliminado: false })
                TempData["Error"] = "Seleccione un ejercicio del catálogo.";
            else if (series < 1 || series > 10)
                TempData["Error"] = "Las series deben estar entre 1 y 10.";
            else if (pesoKg is < 0 or > 500)
                TempData["Error"] = "El peso debe estar entre 0 y 500 kg.";
            else
                _planes.AgregarEjercicioASesion(id, sesionId, new SesionEjercicio
                {
                    EjercicioId = ejercicioId, Series = series, PesoKg = pesoKg,
                    Repeticiones = string.IsNullOrWhiteSpace(repeticiones) ? "10" : repeticiones.Trim(),
                    DescansoSeg = Math.Clamp(descansoSeg, 0, 600)
                });
            return Redirect(Url.Action(nameof(Editar), new { id }) + $"#sesion-{sesionId}");
        }

        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult QuitarEjercicio(int id, int sesionId, int itemId)
        {
            if (MiPlan(id) == null) return NotFound();
            _planes.QuitarEjercicioDeSesion(id, sesionId, itemId);
            return Redirect(Url.Action(nameof(Editar), new { id }) + $"#sesion-{sesionId}");
        }

        private RutinaEditarVM ConstruirVM(PlanEntrenamiento plan)
        {
            var cliente = _clientes.ObtenerPorId(plan.ClienteId)!;
            var ejercicios = _ejercicios.ObtenerTodos().ToDictionary(e => e.Id);

            // Validaciones en vivo del plan
            var val = new List<(bool, string)>
            {
                (cliente.Estado == EstadoCliente.Activo, "El cliente está activo"),
                (plan.Sesiones.Any(), "El plan tiene al menos una sesión"),
                (plan.Sesiones.Any() && plan.Sesiones.All(s => s.Ejercicios.Any()), "Cada sesión tiene ejercicios"),
                (plan.Sesiones.GroupBy(s => s.Dia).All(g => g.Count() == 1), "No hay dos sesiones el mismo día"),
                (plan.Sesiones.SelectMany(s => s.Ejercicios).All(i => ejercicios.TryGetValue(i.EjercicioId, out var e) && !e.Eliminado),
                    "Todos los ejercicios siguen en el catálogo"),
                (plan.FechaFin >= DateTime.Today, "El plan no ha terminado")
            };

            return new RutinaEditarVM
            {
                Plan = plan,
                Cliente = cliente,
                Ejercicios = ejercicios,
                Catalogo = ejercicios.Values.Where(e => !e.Eliminado).OrderBy(e => e.GrupoMuscular).ThenBy(e => e.Nombre).ToList(),
                Validaciones = val
            };
        }

        private PlanEntrenamiento? MiPlan(int id)
        {
            var p = _planes.ObtenerPorId(id);
            return p != null && p.EntrenadorId == UsuarioDemo.EntrenadorId ? p : null;
        }

        private void CargarClientes() =>
            ViewBag.Clientes = new SelectList(
                _clientes.Buscar(c => !c.Eliminado && c.EntrenadorId == UsuarioDemo.EntrenadorId && c.Estado == EstadoCliente.Activo)
                         .OrderBy(c => c.Nombre), "Id", "NombreCompleto");

        private static DateTime ProximoLunes()
        {
            var hoy = DateTime.Today;
            int dias = ((int)DayOfWeek.Monday - (int)hoy.DayOfWeek + 7) % 7;
            return hoy.AddDays(dias == 0 ? 0 : dias);
        }
    }

    // El entrenador administra el catálogo de ejercicios.
    [Area("Coach")]
    public class EjerciciosController : Controller
    {
        private readonly IRepository<Ejercicio> _ejercicios;
        private readonly IPlanRepository _planes;

        public EjerciciosController(IRepository<Ejercicio> ejercicios, IPlanRepository planes)
        {
            _ejercicios = ejercicios;
            _planes = planes;
        }

        public IActionResult Index(string? q, string? grupo) =>
            View(Catalogo.Filtrar(_ejercicios, q, grupo, editable: true));

        public IActionResult Crear() => View(new Ejercicio());

        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult Crear(Ejercicio ejercicio)
        {
            ValidarNombreUnico(ejercicio);
            if (!ModelState.IsValid) return View(ejercicio);
            _ejercicios.Agregar(ejercicio);
            TempData["Exito"] = $"Ejercicio \"{ejercicio.Nombre}\" agregado.";
            return RedirectToAction(nameof(Index));
        }

        public IActionResult Editar(int id)
        {
            var e = _ejercicios.ObtenerPorId(id);
            return e == null || e.Eliminado ? NotFound() : View(e);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult Editar(int id, Ejercicio ejercicio)
        {
            if (_ejercicios.ObtenerPorId(id) is not { Eliminado: false }) return NotFound();
            ejercicio.Id = id;
            ValidarNombreUnico(ejercicio);
            if (!ModelState.IsValid) return View(ejercicio);
            _ejercicios.Actualizar(ejercicio);
            TempData["Exito"] = "Ejercicio actualizado.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult Eliminar(int id)
        {
            var e = _ejercicios.ObtenerPorId(id);
            if (e == null) return NotFound();
            if (_planes.EjercicioEnUso(id))
            {
                TempData["Error"] = $"\"{e.Nombre}\" está en planes activos. Quítelo de esos planes antes de eliminarlo.";
                return RedirectToAction(nameof(Index));
            }
            e.Eliminado = true;
            _ejercicios.Actualizar(e);
            TempData["Exito"] = $"Ejercicio \"{e.Nombre}\" eliminado.";
            return RedirectToAction(nameof(Index));
        }

        private void ValidarNombreUnico(Ejercicio e)
        {
            if (_ejercicios.Buscar(x => !x.Eliminado && x.Id != e.Id && x.Nombre.Equals(e.Nombre?.Trim(), StringComparison.OrdinalIgnoreCase)).Any())
                ModelState.AddModelError(nameof(Ejercicio.Nombre), "Ya existe un ejercicio con ese nombre.");
        }
    }
}
