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
        private readonly IPlanRepository _planes;
        private readonly ClienteResumenService _resumen;

        public ClientesController(IRepository<Cliente> clientes, IRepository<Entrenador> entrenadores,
            IPlanRepository planes, ClienteResumenService resumen)
        {
            _clientes = clientes;
            _entrenadores = entrenadores;
            _planes = planes;
            _resumen = resumen;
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

        public IActionResult Detalle(int id)
        {
            var vm = _resumen.Construir(id);
            return vm == null ? NotFound() : View(vm);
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

        public EntrenadoresController(IRepository<Entrenador> entrenadores, IRepository<Cliente> clientes, IPlanRepository planes)
        {
            _entrenadores = entrenadores;
            _clientes = clientes;
            _planes = planes;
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
        public IActionResult Crear(Entrenador entrenador)
        {
            if (!ModelState.IsValid) return View(entrenador);
            _entrenadores.Agregar(entrenador);
            TempData["Exito"] = $"Entrenador {entrenador.NombreCompleto} creado.";
            return RedirectToAction(nameof(Index));
        }

        public IActionResult Editar(int id)
        {
            var e = _entrenadores.ObtenerPorId(id);
            return e == null || e.Eliminado ? NotFound() : View(e);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult Editar(int id, Entrenador entrenador)
        {
            if (_entrenadores.ObtenerPorId(id) is not { Eliminado: false }) return NotFound();
            entrenador.Id = id;
            if (!ModelState.IsValid) return View(entrenador);
            _entrenadores.Actualizar(entrenador);
            TempData["Exito"] = "Cambios guardados.";
            return RedirectToAction(nameof(Index));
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