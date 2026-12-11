using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using RhynoPerformance.Controllers;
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

                // Sin días fijos: "hoy" muestra lo que los clientes entrenaron hoy
                foreach (var h in hechos.Where(h => h.PlanId == plan.Id && h.Fecha.Date == hoy))
                    if (plan.Sesiones.FirstOrDefault(s => s.Id == h.SesionId) is { } s)
                        vm.Hoy.Add((c, s, true));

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
        private readonly IRepository<NotaCliente> _notas;
        private readonly IPlanRepository _planes;
        private readonly IEntrenamientoRepository _entrenamientos;
        private readonly IMedicionRepository _mediciones;
        private readonly HistorialClienteService _historial;

        public ClientesController(IRepository<Cliente> clientes, IRepository<NotaCliente> notas, IPlanRepository planes,
            IEntrenamientoRepository entrenamientos, IMedicionRepository mediciones, HistorialClienteService historial)
        {
            _clientes = clientes;
            _notas = notas;
            _planes = planes;
            _entrenamientos = entrenamientos;
            _mediciones = mediciones;
            _historial = historial;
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

        // Perfil completo: resumen, rutinas, avance (filtrable por meses), entrenamientos y notas
        public IActionResult Detalle(int id, string? desde, string? hasta)
        {
            if (MiCliente(id) == null) return NotFound();
            return View(_historial.Construir(id, desde, hasta, "Coach"));
        }

        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult AgregarMedicion(int id, [Bind(Prefix = "NuevaMedicion")] Medicion medicion)
        {
            if (MiCliente(id) == null) return NotFound();
            if (medicion.Fecha.Date > DateTime.Today)
                ModelState.AddModelError("NuevaMedicion.Fecha", "La fecha no puede ser futura.");

            if (!ModelState.IsValid)
            {
                var vm = _historial.Construir(id, null, null, "Coach")!;
                vm.NuevaMedicion = medicion;
                return View(nameof(Detalle), vm);
            }

            medicion.ClienteId = id;
            medicion.EntrenadorId = UsuarioDemo.EntrenadorId;
            _mediciones.Agregar(medicion);
            TempData["Exito"] = "Medición registrada.";
            return Redirect(Url.Action(nameof(Detalle), new { id }) + "#avance");
        }

        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult AgregarNota(int id, string? texto, bool importante)
        {
            if (MiCliente(id) == null) return NotFound();
            texto = texto?.Trim();
            if (string.IsNullOrEmpty(texto) || texto.Length > 500)
                TempData["Error"] = "Escriba la nota (máximo 500 caracteres).";
            else
            {
                _notas.Agregar(new NotaCliente { ClienteId = id, EntrenadorId = UsuarioDemo.EntrenadorId, Texto = texto, Importante = importante, Fecha = DateTime.Now });
                TempData["Exito"] = "Nota guardada.";
            }
            return Redirect(Url.Action(nameof(Detalle), new { id }) + "#notas");
        }

        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult MarcarNota(int id, int notaId)
        {
            if (MiCliente(id) == null || _notas.ObtenerPorId(notaId) is not { } n || n.ClienteId != id) return NotFound();
            n.Importante = !n.Importante;
            _notas.Actualizar(n);
            return Redirect(Url.Action(nameof(Detalle), new { id }) + "#notas");
        }

        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult EliminarNota(int id, int notaId)
        {
            if (MiCliente(id) == null || _notas.ObtenerPorId(notaId) is not { } n || n.ClienteId != id) return NotFound();
            _notas.Eliminar(notaId);
            TempData["Exito"] = "Nota eliminada.";
            return Redirect(Url.Action(nameof(Detalle), new { id }) + "#notas");
        }

        // Descarga el historial del cliente en CSV (se abre en Excel)
        public IActionResult Exportar(int id, string? desde, string? hasta)
        {
            if (MiCliente(id) == null) return NotFound();
            var vm = _historial.Construir(id, desde, hasta, "Coach")!;
            return File(Exportador.HistorialCliente(vm), "text/csv", $"historial-{Exportador.NombreArchivo(vm.Cliente.NombreCompleto)}.csv");
        }

        // Página lista para imprimir o guardar como PDF
        public IActionResult Reporte(int id, string? desde, string? hasta)
        {
            if (MiCliente(id) == null) return NotFound();
            return View("~/Views/Shared/ReporteCliente.cshtml", _historial.Construir(id, desde, hasta, "Coach"));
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

    // ===== Biblioteca de rutinas: "mis rutinas" y las precreadas del gimnasio =====
    [Area("Coach")]
    public class RutinasController : RutinaEditableController
    {
        private readonly IRepository<RutinaPlantilla> _rutinas;
        private readonly IPlanRepository _planes;

        public RutinasController(IRepository<RutinaPlantilla> rutinas, IPlanRepository planes,
            IRepository<Ejercicio> ejercicios, EditorSesiones editor) : base(editor, ejercicios)
        {
            _rutinas = rutinas;
            _planes = planes;
        }

        // vista = mias | gimnasio
        public IActionResult Index(string? vista, string? categoria, string? q)
        {
            int yo = UsuarioDemo.EntrenadorId;
            var todas = _rutinas.Buscar(r => !r.Eliminado && (r.EntrenadorId == null || r.EntrenadorId == yo)).ToList();
            vista = vista == "gimnasio" ? "gimnasio" : "mias";
            var lista = todas.Where(r => vista == "gimnasio" ? r.EsDelGimnasio : r.EntrenadorId == yo);
            if (!string.IsNullOrEmpty(categoria)) lista = lista.Where(r => r.Categoria == categoria);
            if (!string.IsNullOrWhiteSpace(q))
                lista = lista.Where(r => r.Nombre.Contains(q.Trim(), StringComparison.OrdinalIgnoreCase)
                                      || (r.Objetivo ?? "").Contains(q.Trim(), StringComparison.OrdinalIgnoreCase));

            var planes = _planes.ObtenerPorEntrenador(yo).ToList();
            return View(new BibliotecaVM
            {
                Vista = vista,
                Categoria = categoria,
                Q = q,
                Rutinas = lista.OrderBy(r => r.Categoria).ThenBy(r => r.Nombre).ToList(),
                TotalMias = todas.Count(r => r.EntrenadorId == yo),
                TotalGimnasio = todas.Count(r => r.EsDelGimnasio),
                VecesAsignada = todas.ToDictionary(r => r.Id, r => planes.Count(p => p.PlantillaId == r.Id)),
                YaCopiadas = todas.Where(r => r.EntrenadorId == yo && r.CopiadaDeId.HasValue).Select(r => r.CopiadaDeId!.Value).ToHashSet()
            });
        }

        public IActionResult Crear() => View(new RutinaPlantilla());

        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult Crear(RutinaPlantilla rutina)
        {
            if (!RutinaPlantilla.Categorias.Contains(rutina.Categoria))
                ModelState.AddModelError(nameof(rutina.Categoria), "Seleccione una categoría.");
            if (!ModelState.IsValid) return View(rutina);
            rutina.EntrenadorId = UsuarioDemo.EntrenadorId;
            rutina.Sesiones = new();
            _rutinas.Agregar(rutina);
            TempData["Exito"] = "Rutina creada. Ahora agregue las sesiones y los ejercicios.";
            return RedirectToAction(nameof(Editar), new { id = rutina.Id });
        }

        // Las precreadas del gimnasio se ven pero no se editan: primero se copian a "mis rutinas"
        public IActionResult Editar(int id)
        {
            var r = _rutinas.ObtenerPorId(id);
            if (r == null || r.Eliminado || (r.EntrenadorId != null && r.EntrenadorId != UsuarioDemo.EntrenadorId)) return NotFound();
            var ejercicios = EjerciciosRepo.ObtenerTodos().ToDictionary(e => e.Id);
            return View(new EditorRutinaVM
            {
                Plantilla = r,
                SoloLectura = r.EsDelGimnasio,
                Ejercicios = ejercicios,
                Catalogo = ejercicios.Values.Where(e => !e.Eliminado).OrderBy(e => e.GrupoMuscular).ThenBy(e => e.Nombre).ToList(),
                Validaciones = new()
                {
                    (r.Sesiones.Any(), "Tiene al menos una sesión"),
                    (r.Sesiones.Any() && r.Sesiones.All(s => s.Ejercicios.Any()), "Cada sesión tiene ejercicios")
                }
            });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult GuardarDatos(int id, string? nombre, string? categoria, string? objetivo, Dificultad nivel, int semanas)
        {
            var r = Mia(id);
            if (r == null) return NotFound();
            if (string.IsNullOrWhiteSpace(nombre) || nombre.Length > 80 || semanas < 1 || semanas > 52 || !RutinaPlantilla.Categorias.Contains(categoria))
                TempData["Error"] = "Revise el nombre, la categoría y las semanas (1 a 52).";
            else
            {
                r.Nombre = nombre.Trim();
                r.Categoria = categoria!;
                r.Objetivo = string.IsNullOrWhiteSpace(objetivo) ? null : objetivo.Trim();
                r.Nivel = nivel;
                r.Semanas = semanas;
                _rutinas.Actualizar(r);
                TempData["Exito"] = "Datos de la rutina guardados.";
            }
            return RedirectToAction(nameof(Editar), new { id });
        }

        // Copia una precreada (o una propia) a "mis rutinas" para poder ajustarla
        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult Copiar(int id)
        {
            var origen = _rutinas.ObtenerPorId(id);
            if (origen == null || origen.Eliminado || (origen.EntrenadorId != null && origen.EntrenadorId != UsuarioDemo.EntrenadorId)) return NotFound();
            var copia = new RutinaPlantilla
            {
                EntrenadorId = UsuarioDemo.EntrenadorId,
                CopiadaDeId = origen.EsDelGimnasio ? origen.Id : origen.CopiadaDeId,
                Nombre = origen.EsDelGimnasio ? origen.Nombre : origen.Nombre + " (copia)",
                Categoria = origen.Categoria,
                Objetivo = origen.Objetivo,
                Nivel = origen.Nivel,
                Semanas = origen.Semanas,
                Sesiones = Editor.Copiar(origen.Sesiones)
            };
            _rutinas.Agregar(copia);
            TempData["Exito"] = $"«{copia.Nombre}» se agregó a sus rutinas. Ya puede ajustarla.";
            return RedirectToAction(nameof(Editar), new { id = copia.Id });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult Eliminar(int id)
        {
            var r = Mia(id);
            if (r == null) return NotFound();
            r.Eliminado = true;   // las rutinas ya asignadas a clientes no cambian
            _rutinas.Actualizar(r);
            TempData["Exito"] = $"«{r.Nombre}» se quitó de sus rutinas.";
            return RedirectToAction(nameof(Index));
        }

        private RutinaPlantilla? Mia(int id)
        {
            var r = _rutinas.ObtenerPorId(id);
            return r != null && !r.Eliminado && r.EntrenadorId == UsuarioDemo.EntrenadorId ? r : null;
        }

        protected override List<Sesion>? SesionesEditables(int id) => Mia(id)?.Sesiones;
        protected override void Guardar(int id) { if (Mia(id) is { } r) _rutinas.Actualizar(r); }
    }

    // ===== Rutinas asignadas a cada cliente: crear, programar, editar y terminar =====
    [Area("Coach")]
    public class PlanesController : RutinaEditableController
    {
        private readonly IPlanRepository _planes;
        private readonly IRepository<Cliente> _clientes;
        private readonly IRepository<RutinaPlantilla> _rutinas;
        private readonly IEntrenamientoRepository _entrenamientos;

        public PlanesController(IPlanRepository planes, IRepository<Cliente> clientes, IRepository<RutinaPlantilla> rutinas,
            IEntrenamientoRepository entrenamientos, IRepository<Ejercicio> ejercicios, EditorSesiones editor) : base(editor, ejercicios)
        {
            _planes = planes;
            _clientes = clientes;
            _rutinas = rutinas;
            _entrenamientos = entrenamientos;
        }

        public IActionResult Index() => RedirectToAction("Index", "Clientes");

        // Asignar una rutina: desde la biblioteca (plantillaId) o en blanco.
        // Puede empezar hoy, apenas termine la actual, o en una fecha.
        public IActionResult Crear(int? clienteId, int? plantillaId)
        {
            var vm = new AsignarRutinaVM { ClienteId = clienteId ?? 0, PlantillaId = plantillaId };
            if (plantillaId.HasValue && Plantilla(plantillaId.Value) is { } p)
            {
                vm.Nombre = p.Nombre;
                vm.Objetivo = p.Objetivo;
                vm.Semanas = p.Semanas;
            }
            Cargar(vm);
            // Si el cliente no tiene una rutina vigente, lo lógico es empezar hoy
            if (clienteId.HasValue && vm.UltimaPorCliente.GetValueOrDefault(clienteId.Value) == null)
                vm.Inicio = "hoy";
            return View(vm);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult Crear(AsignarRutinaVM vm)
        {
            var cliente = _clientes.ObtenerPorId(vm.ClienteId);
            var plantilla = vm.PlantillaId.HasValue ? Plantilla(vm.PlantillaId.Value) : null;
            if (cliente == null || cliente.Eliminado || cliente.EntrenadorId != UsuarioDemo.EntrenadorId)
                ModelState.AddModelError(nameof(vm.ClienteId), "Seleccione uno de sus clientes.");
            if (string.IsNullOrWhiteSpace(vm.Nombre) || vm.Nombre.Length > 80)
                ModelState.AddModelError(nameof(vm.Nombre), "Escriba el nombre de la rutina.");
            if (vm.Semanas < 1 || vm.Semanas > 52)
                ModelState.AddModelError(nameof(vm.Semanas), "Entre 1 y 52 semanas.");

            var hoy = DateTime.Today;
            var vigentes = cliente == null ? new() : _planes.ObtenerPorCliente(cliente.Id).Where(p => p.Activo && p.FechaFin >= hoy).ToList();
            PlanEntrenamiento? reemplazar = null;
            DateTime inicio = vm.Inicio switch
            {
                "alTerminar" => vigentes.Any() ? vigentes.Max(p => p.FechaFin).Date.AddDays(1) : hoy,
                "fecha" => vm.Fecha.Date,
                _ => hoy
            };
            if (vm.Inicio == "hoy") reemplazar = vigentes.FirstOrDefault(p => p.Estado(hoy) == EstadoPlan.EnProgreso);
            if (vm.Inicio == "fecha" && inicio < hoy.AddDays(-30))
                ModelState.AddModelError(nameof(vm.Fecha), "La fecha de inicio es demasiado antigua.");

            var nuevo = new PlanEntrenamiento
            {
                ClienteId = vm.ClienteId, EntrenadorId = UsuarioDemo.EntrenadorId, Nombre = vm.Nombre?.Trim() ?? "",
                Objetivo = string.IsNullOrWhiteSpace(vm.Objetivo) ? null : vm.Objetivo.Trim(),
                FechaInicio = inicio, Semanas = vm.Semanas, Activo = true, PlantillaId = plantilla?.Id
            };
            var choque = vigentes.FirstOrDefault(p => p != reemplazar && nuevo.SeCruzaCon(p));
            if (choque != null)
                ModelState.AddModelError(nameof(vm.Inicio),
                    $"Se cruza con «{choque.Nombre}» ({Formato.FechaCorta(choque.FechaInicio)} – {Formato.Fecha(choque.FechaFin)}). Elija «Al terminar la actual» u otra fecha.");

            if (!ModelState.IsValid)
            {
                vm.Plantilla = plantilla;
                Cargar(vm);
                return View(vm);
            }

            // Empezar hoy reemplaza la rutina en curso: queda en el historial como «Reemplazada»
            if (reemplazar != null)
            {
                reemplazar.Activo = false;
                _planes.Actualizar(reemplazar);
            }
            if (plantilla != null) nuevo.Sesiones = Editor.Copiar(plantilla.Sesiones);
            _planes.Agregar(nuevo);

            TempData["Exito"] = (nuevo.Estado(hoy) == EstadoPlan.Programada
                    ? $"Rutina programada: empieza el {Formato.Fecha(nuevo.FechaInicio)}."
                    : "Rutina asignada.")
                + (plantilla != null ? " Se cargó con las sesiones de la biblioteca; ajústela si hace falta." : " Ahora agregue las sesiones y los ejercicios.");
            return RedirectToAction(nameof(Editar), new { id = nuevo.Id });
        }

        public IActionResult Editar(int id)
        {
            var plan = MiPlan(id);
            if (plan == null) return NotFound();
            var cliente = _clientes.ObtenerPorId(plan.ClienteId)!;
            var ejercicios = EjerciciosRepo.ObtenerTodos().ToDictionary(e => e.Id);
            var otros = _planes.ObtenerPorCliente(plan.ClienteId).ToList();
            return View(new EditorRutinaVM
            {
                Plan = plan,
                Cliente = cliente,
                Ejercicios = ejercicios,
                Catalogo = ejercicios.Values.Where(e => !e.Eliminado).OrderBy(e => e.GrupoMuscular).ThenBy(e => e.Nombre).ToList(),
                SesionesConRegistro = _entrenamientos.ObtenerPorCliente(plan.ClienteId).Where(h => h.PlanId == plan.Id).Select(h => h.SesionId).ToHashSet(),
                Validaciones = new()
                {
                    (cliente.Estado == EstadoCliente.Activo, "El cliente está activo"),
                    (plan.Sesiones.Any(), "La rutina tiene al menos una sesión"),
                    (plan.Sesiones.Any() && plan.Sesiones.All(s => s.Ejercicios.Any()), "Cada sesión tiene ejercicios"),
                    (plan.Sesiones.SelectMany(s => s.Ejercicios).All(i => ejercicios.TryGetValue(i.EjercicioId, out var e) && !e.Eliminado),
                        "Todos los ejercicios siguen en el catálogo"),
                    (!otros.Any(o => plan.SeCruzaCon(o)), "No se cruza con otra rutina del cliente")
                }
            });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult GuardarDatos(int id, string? nombre, string? objetivo, DateTime fechaInicio, int semanas)
        {
            var plan = MiPlan(id);
            if (plan == null) return NotFound();
            if (string.IsNullOrWhiteSpace(nombre) || nombre.Length > 80 || semanas < 1 || semanas > 52)
            {
                TempData["Error"] = "Revise el nombre y la duración (1 a 52 semanas).";
                return RedirectToAction(nameof(Editar), new { id });
            }
            var prueba = new PlanEntrenamiento { Id = plan.Id, FechaInicio = fechaInicio.Date, Semanas = semanas };
            var choque = _planes.ObtenerPorCliente(plan.ClienteId).FirstOrDefault(o => prueba.SeCruzaCon(o));
            if (plan.Activo && choque != null)
            {
                TempData["Error"] = $"Con esas fechas se cruza con «{choque.Nombre}». Ajuste el inicio o las semanas.";
                return RedirectToAction(nameof(Editar), new { id });
            }
            plan.Nombre = nombre.Trim();
            plan.Objetivo = string.IsNullOrWhiteSpace(objetivo) ? null : objetivo.Trim();
            plan.FechaInicio = fechaInicio.Date;
            plan.Semanas = semanas;
            _planes.Actualizar(plan);
            TempData["Exito"] = "Datos de la rutina guardados.";
            return RedirectToAction(nameof(Editar), new { id });
        }

        // Termina la rutina antes de tiempo (queda en el historial como «Reemplazada»)
        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult Terminar(int id)
        {
            var plan = MiPlan(id);
            if (plan == null) return NotFound();
            plan.Activo = false;
            _planes.Actualizar(plan);
            TempData["Exito"] = $"«{plan.Nombre}» se terminó. Queda en el historial del cliente.";
            return Redirect(Url.Action("Detalle", "Clientes", new { id = plan.ClienteId }) + "#rutinas");
        }

        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult Reactivar(int id)
        {
            var plan = MiPlan(id);
            if (plan == null) return NotFound();
            if (_planes.ObtenerPorCliente(plan.ClienteId).FirstOrDefault(o => plan.SeCruzaCon(o)) is { } choque)
                TempData["Error"] = $"No se puede reactivar: se cruza con «{choque.Nombre}».";
            else
            {
                plan.Activo = true;
                _planes.Actualizar(plan);
                TempData["Exito"] = $"«{plan.Nombre}» está activa otra vez.";
            }
            return Redirect(Url.Action("Detalle", "Clientes", new { id = plan.ClienteId }) + "#rutinas");
        }

        // Guarda esta rutina en "mis rutinas" para reutilizarla con otros clientes
        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult GuardarEnBiblioteca(int id, string? categoria)
        {
            var plan = MiPlan(id);
            if (plan == null) return NotFound();
            var r = new RutinaPlantilla
            {
                EntrenadorId = UsuarioDemo.EntrenadorId,
                Nombre = plan.Nombre,
                Categoria = RutinaPlantilla.Categorias.Contains(categoria) ? categoria! : "Cuerpo completo",
                Objetivo = plan.Objetivo,
                Semanas = plan.Semanas,
                Sesiones = Editor.Copiar(plan.Sesiones)
            };
            _rutinas.Agregar(r);
            TempData["Exito"] = $"«{r.Nombre}» se guardó en sus rutinas.";
            return RedirectToAction(nameof(Editar), new { id });
        }

        private PlanEntrenamiento? MiPlan(int id)
        {
            var p = _planes.ObtenerPorId(id);
            return p != null && p.EntrenadorId == UsuarioDemo.EntrenadorId ? p : null;
        }

        private RutinaPlantilla? Plantilla(int id)
        {
            var r = _rutinas.ObtenerPorId(id);
            return r != null && !r.Eliminado && (r.EntrenadorId == null || r.EntrenadorId == UsuarioDemo.EntrenadorId) ? r : null;
        }

        private void Cargar(AsignarRutinaVM vm)
        {
            var hoy = DateTime.Today;
            vm.Clientes = _clientes.Buscar(c => !c.Eliminado && c.EntrenadorId == UsuarioDemo.EntrenadorId && c.Estado != EstadoCliente.Inactivo)
                                   .OrderBy(c => c.Nombre).ToList();
            vm.Plantillas = _rutinas.Buscar(r => !r.Eliminado && (r.EntrenadorId == null || r.EntrenadorId == UsuarioDemo.EntrenadorId))
                                    .OrderBy(r => r.EntrenadorId == null).ThenBy(r => r.Nombre).ToList();
            vm.Plantilla ??= vm.PlantillaId.HasValue ? Plantilla(vm.PlantillaId.Value) : null;
            vm.UltimaPorCliente = vm.Clientes.ToDictionary(c => c.Id,
                c => _planes.ObtenerPorCliente(c.Id).Where(p => p.Activo && p.FechaFin >= hoy).OrderByDescending(p => p.FechaFin).FirstOrDefault());
        }

        protected override List<Sesion>? SesionesEditables(int id) => MiPlan(id)?.Sesiones;
        protected override void Guardar(int id) { if (MiPlan(id) is { } p) _planes.Actualizar(p); }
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
