using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using RhynoPerformance.Models.Entidades;
using RhynoPerformance.Models.ViewModels;
using RhynoPerformance.Repositories;
using RhynoPerformance.Services;

namespace RhynoPerformance.Areas.Admin.Controllers
{
    // Cuando Identity tenga roles, activar en cada controlador:
    // [Authorize(Roles = "Administrador")]

    [Area("Admin")]
    public class DashboardController : Controller
    {
        private readonly IRepository<Cliente> _clientes;
        private readonly IRepository<Entrenador> _entrenadores;
        private readonly IRepository<Ejercicio> _ejercicios;

        public DashboardController(IRepository<Cliente> clientes, IRepository<Entrenador> entrenadores, IRepository<Ejercicio> ejercicios)
        {
            _clientes = clientes;
            _entrenadores = entrenadores;
            _ejercicios = ejercicios;
        }

        public IActionResult Index()
        {
            var clientes = _clientes.Buscar(c => !c.Eliminado).ToList();
            var activos = clientes.Where(c => c.Estado == EstadoCliente.Activo).ToList();
            var entrenadores = _entrenadores.Buscar(e => !e.Eliminado).ToList();

            var vm = new AdminDashboardVM
            {
                ClientesActivos = activos.Count,
                PagoPendiente = clientes.Count(c => c.Estado == EstadoCliente.PagoPendiente),
                TotalEntrenadores = entrenadores.Count,
                TotalEjercicios = _ejercicios.Buscar(e => !e.Eliminado).Count(),
                IngresoMensual = activos.Sum(c => Membresias.Precio(c.Membresia)),
                PorMembresia = Enum.GetValues<TipoMembresia>().ToDictionary(m => m, m => activos.Count(c => c.Membresia == m)),
                Recientes = clientes.OrderByDescending(c => c.FechaIngreso).Take(5).ToList(),
                SinEntrenador = clientes.Where(c => c.EntrenadorId == null && c.Estado != EstadoCliente.Inactivo).ToList(),
                ConPagoPendiente = clientes.Where(c => c.Estado == EstadoCliente.PagoPendiente).ToList(),
                Carga = entrenadores.Select(e => (e, activos.Count(c => c.EntrenadorId == e.Id))).ToList()
            };
            return View(vm);
        }
    }

    [Area("Admin")]
    public class ClientesController : Controller
    {
        private readonly IRepository<Cliente> _clientes;
        private readonly IRepository<Entrenador> _entrenadores;
        private readonly IRepository<NotaCliente> _notas;
        private readonly IRepository<Ejercicio> _ejercicios;
        private readonly IPlanRepository _planes;
        private readonly HistorialClienteService _historial;

        public ClientesController(IRepository<Cliente> clientes, IRepository<Entrenador> entrenadores, IRepository<NotaCliente> notas,
            IRepository<Ejercicio> ejercicios, IPlanRepository planes, HistorialClienteService historial)
        {
            _clientes = clientes;
            _entrenadores = entrenadores;
            _notas = notas;
            _ejercicios = ejercicios;
            _planes = planes;
            _historial = historial;
        }

        public IActionResult Index(string? q, EstadoCliente? estado, TipoMembresia? membresia)
        {
            var lista = _clientes.Buscar(c => !c.Eliminado);
            if (!string.IsNullOrWhiteSpace(q))
            {
                var t = q.Trim().ToLower();
                lista = lista.Where(c => c.NombreCompleto.ToLower().Contains(t) || c.Correo.ToLower().Contains(t) || c.Telefono.Contains(t));
            }
            if (estado.HasValue) lista = lista.Where(c => c.Estado == estado);
            if (membresia.HasValue) lista = lista.Where(c => c.Membresia == membresia);

            return View(new ClienteListaVM
            {
                Clientes = lista.OrderBy(c => c.Nombre).ToList(),
                Entrenadores = _entrenadores.ObtenerTodos().ToDictionary(e => e.Id),
                Q = q,
                Estado = estado,
                Membresia = membresia
            });
        }

        // Perfil completo: rutinas, avance (filtrable por meses), entrenamientos y notas
        public IActionResult Detalle(int id, string? desde, string? hasta)
        {
            var vm = _historial.Construir(id, desde, hasta, "Admin");
            return vm == null ? NotFound() : View(vm);
        }

        // Una rutina del historial del cliente, solo para consultar
        public IActionResult Rutina(int id)
        {
            var plan = _planes.ObtenerPorId(id);
            var cliente = plan == null ? null : _clientes.ObtenerPorId(plan.ClienteId);
            if (plan == null || cliente == null) return NotFound();
            return View(new EditorRutinaVM
            {
                Plan = plan, Cliente = cliente, SoloLectura = true,
                Ejercicios = _ejercicios.ObtenerTodos().ToDictionary(e => e.Id)
            });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult AgregarNota(int id, string? texto, bool importante)
        {
            if (_clientes.ObtenerPorId(id) is not { Eliminado: false }) return NotFound();
            texto = texto?.Trim();
            if (string.IsNullOrEmpty(texto) || texto.Length > 500)
                TempData["Error"] = "Escriba la nota (máximo 500 caracteres).";
            else
            {
                _notas.Agregar(new NotaCliente { ClienteId = id, Texto = texto, Importante = importante, Fecha = DateTime.Now });
                TempData["Exito"] = "Nota guardada.";
            }
            return Redirect(Url.Action(nameof(Detalle), new { id }) + "#notas");
        }

        public IActionResult Exportar(int id, string? desde, string? hasta)
        {
            var vm = _historial.Construir(id, desde, hasta, "Admin");
            if (vm == null) return NotFound();
            return File(Exportador.HistorialCliente(vm), "text/csv", $"historial-{Exportador.NombreArchivo(vm.Cliente.NombreCompleto)}.csv");
        }

        public IActionResult Reporte(int id, string? desde, string? hasta)
        {
            var vm = _historial.Construir(id, desde, hasta, "Admin");
            return vm == null ? NotFound() : View("~/Views/Shared/ReporteCliente.cshtml", vm);
        }

        public IActionResult Crear()
        {
            CargarEntrenadores();
            return View(new Cliente());
        }

        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult Crear(Cliente cliente)
        {
            ValidarCorreoUnico(cliente);
            if (!ModelState.IsValid)
            {
                CargarEntrenadores();
                return View(cliente);
            }
            _clientes.Agregar(cliente);
            TempData["Exito"] = $"Cliente {cliente.NombreCompleto} creado.";
            return RedirectToAction(nameof(Index));
        }

        public IActionResult Editar(int id)
        {
            var cliente = _clientes.ObtenerPorId(id);
            if (cliente == null || cliente.Eliminado) return NotFound();
            CargarEntrenadores();
            return View(cliente);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult Editar(int id, Cliente cliente)
        {
            if (_clientes.ObtenerPorId(id) is not { Eliminado: false }) return NotFound();
            cliente.Id = id;
            ValidarCorreoUnico(cliente);
            if (!ModelState.IsValid)
            {
                CargarEntrenadores();
                return View(cliente);
            }
            _clientes.Actualizar(cliente);
            TempData["Exito"] = "Cambios guardados.";
            return RedirectToAction(nameof(Detalle), new { id });
        }

        // Eliminación lógica: se marca como eliminado y se desactiva su plan.
        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult Eliminar(int id)
        {
            var cliente = _clientes.ObtenerPorId(id);
            if (cliente == null) return NotFound();
            cliente.Eliminado = true;
            cliente.Estado = EstadoCliente.Inactivo;
            _clientes.Actualizar(cliente);
            if (_planes.ObtenerActivoPorCliente(id) is { } plan)
            {
                plan.Activo = false;
                _planes.Actualizar(plan);
            }
            TempData["Exito"] = $"Cliente {cliente.NombreCompleto} eliminado.";
            return RedirectToAction(nameof(Index));
        }

        private void ValidarCorreoUnico(Cliente c)
        {
            if (_clientes.Buscar(x => !x.Eliminado && x.Id != c.Id && x.Correo.Equals(c.Correo, StringComparison.OrdinalIgnoreCase)).Any())
                ModelState.AddModelError(nameof(Cliente.Correo), "Ya existe un cliente con ese correo.");
        }

        private void CargarEntrenadores() =>
            ViewBag.Entrenadores = new SelectList(_entrenadores.Buscar(e => !e.Eliminado && e.Activo), "Id", "NombreCompleto");
    }

    [Area("Admin")]
    public class EntrenadoresController : Controller
    {
        private readonly IRepository<Entrenador> _entrenadores;
        private readonly IRepository<Cliente> _clientes;
        private readonly IPlanRepository _planes;
        private readonly AlmacenFotos _fotos;

        public EntrenadoresController(IRepository<Entrenador> entrenadores, IRepository<Cliente> clientes, IPlanRepository planes, AlmacenFotos fotos)
        {
            _entrenadores = entrenadores;
            _clientes = clientes;
            _planes = planes;
            _fotos = fotos;
        }

        public IActionResult Index()
        {
            var clientes = _clientes.Buscar(c => !c.Eliminado).ToList();
            var vm = _entrenadores.Buscar(e => !e.Eliminado)
                .Select(e => new EntrenadorTarjetaVM
                {
                    Entrenador = e,
                    Clientes = clientes.Count(c => c.EntrenadorId == e.Id),
                    PlanesActivos = _planes.ObtenerPorEntrenador(e.Id).Count(p => p.Activo)
                }).ToList();
            return View(vm);
        }

        public IActionResult Crear() => View(new Entrenador());

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Crear(Entrenador entrenador, IFormFile? foto)
        {
            ValidarFoto(foto);
            if (!ModelState.IsValid) return View(entrenador);
            if (foto != null) entrenador.FotoUrl = await _fotos.GuardarAsync(foto, "entrenadores");
            _entrenadores.Agregar(entrenador);
            TempData["Exito"] = $"Entrenador {entrenador.NombreCompleto} creado." +
                (entrenador.MostrarEnInicio && entrenador.Activo ? " Ya aparece en la página de inicio." : "");
            return RedirectToAction(nameof(Index));
        }

        public IActionResult Editar(int id)
        {
            var e = _entrenadores.ObtenerPorId(id);
            return e == null || e.Eliminado ? NotFound() : View(e);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Editar(int id, Entrenador entrenador, IFormFile? foto, bool quitarFoto)
        {
            if (_entrenadores.ObtenerPorId(id) is not { Eliminado: false } actual) return NotFound();
            entrenador.Id = id;
            entrenador.FotoUrl = actual.FotoUrl;   // la ruta de la foto nunca viene del formulario
            ValidarFoto(foto);
            if (!ModelState.IsValid) return View(entrenador);

            if (foto != null || quitarFoto)
            {
                _fotos.Borrar(actual.FotoUrl);
                entrenador.FotoUrl = foto != null ? await _fotos.GuardarAsync(foto, "entrenadores") : null;
            }
            _entrenadores.Actualizar(entrenador);
            TempData["Exito"] = "Cambios guardados.";
            return RedirectToAction(nameof(Index));
        }

        // Muestra u oculta al entrenador en la página de inicio
        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult CambiarInicio(int id)
        {
            var e = _entrenadores.ObtenerPorId(id);
            if (e == null || e.Eliminado) return NotFound();
            e.MostrarEnInicio = !e.MostrarEnInicio;
            _entrenadores.Actualizar(e);
            TempData["Exito"] = e.MostrarEnInicio
                ? $"{e.NombreCompleto} ahora aparece en la página de inicio."
                : $"{e.NombreCompleto} ya no aparece en la página de inicio.";
            return RedirectToAction(nameof(Index));
        }

        private void ValidarFoto(IFormFile? foto)
        {
            if (foto != null && AlmacenFotos.Validar(foto) is string error)
                ModelState.AddModelError("foto", error);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult Eliminar(int id)
        {
            var e = _entrenadores.ObtenerPorId(id);
            if (e == null) return NotFound();

            int asignados = _clientes.Buscar(c => !c.Eliminado && c.EntrenadorId == id).Count();
            if (asignados > 0)
            {
                TempData["Error"] = $"{e.NombreCompleto} tiene {asignados} cliente(s) asignado(s). Reasígnelos antes de eliminar.";
                return RedirectToAction(nameof(Index));
            }
            e.Eliminado = true;
            e.Activo = false;
            _entrenadores.Actualizar(e);
            TempData["Exito"] = $"Entrenador {e.NombreCompleto} eliminado.";
            return RedirectToAction(nameof(Index));
        }
    }

    // El administrador solo consulta el catálogo; lo administran los entrenadores.
    [Area("Admin")]
    public class EjerciciosController : Controller
    {
        private readonly IRepository<Ejercicio> _ejercicios;

        public EjerciciosController(IRepository<Ejercicio> ejercicios) => _ejercicios = ejercicios;

        public IActionResult Index(string? q, string? grupo) =>
            View(Catalogo.Filtrar(_ejercicios, q, grupo, editable: false));
    }
}