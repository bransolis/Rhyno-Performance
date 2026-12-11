using Microsoft.AspNetCore.Mvc;
using RhynoPerformance.Models.Entidades;
using RhynoPerformance.Models.ViewModels;
using RhynoPerformance.Repositories;
using RhynoPerformance.Services;

namespace RhynoPerformance.Areas.Admin.Controllers
{
    // Contenido de la página pública que administra el gimnasio:
    // la galería por secciones y el calendario de clases.
    // Cuando Identity tenga roles, activar: [Authorize(Roles = "Administrador")]

    [Area("Admin")]
    public class GaleriaController : Controller
    {
        private readonly IRepository<GaleriaSeccion> _secciones;
        private readonly IRepository<GaleriaFoto> _fotos;
        private readonly AlmacenFotos _almacen;

        private static readonly string[] Colores = { "orange", "cyan", "purple", "yellow" };

        public GaleriaController(IRepository<GaleriaSeccion> secciones, IRepository<GaleriaFoto> fotos, AlmacenFotos almacen)
        {
            _secciones = secciones;
            _fotos = fotos;
            _almacen = almacen;
        }

        public IActionResult Index(int? seccion)
        {
            var secciones = _secciones.ObtenerTodos().OrderBy(s => s.Orden).ToList();
            var fotos = _fotos.ObtenerTodos().ToList();
            var actual = secciones.FirstOrDefault(s => s.Id == seccion) ?? secciones.FirstOrDefault();

            return View(new GaleriaAdminVM
            {
                Secciones = secciones.Select(s => (s, fotos.Count(f => f.SeccionId == s.Id))).ToList(),
                Actual = actual,
                Fotos = actual == null ? new() : fotos.Where(f => f.SeccionId == actual.Id).OrderByDescending(f => f.Id).ToList()
            });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult CrearSeccion(string? nombre)
        {
            nombre = nombre?.Trim();
            if (string.IsNullOrEmpty(nombre) || nombre.Length > 40)
            {
                TempData["Error"] = "Escriba un nombre de hasta 40 caracteres.";
                return RedirectToAction(nameof(Index));
            }
            var secciones = _secciones.ObtenerTodos().ToList();
            if (secciones.Any(s => s.Nombre.Equals(nombre, StringComparison.OrdinalIgnoreCase)))
            {
                TempData["Error"] = $"Ya existe la sección «{nombre}».";
                return RedirectToAction(nameof(Index));
            }
            var nueva = new GaleriaSeccion
            {
                Nombre = nombre,
                Color = Colores[secciones.Count % Colores.Length],
                Orden = secciones.Select(s => s.Orden).DefaultIfEmpty(0).Max() + 1
            };
            _secciones.Agregar(nueva);
            TempData["Exito"] = $"Sección «{nombre}» creada. Ya puede subirle fotos.";
            return RedirectToAction(nameof(Index), new { seccion = nueva.Id });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult RenombrarSeccion(int id, string? nombre)
        {
            var s = _secciones.ObtenerPorId(id);
            if (s == null) return NotFound();
            nombre = nombre?.Trim();
            if (string.IsNullOrEmpty(nombre) || nombre.Length > 40)
                TempData["Error"] = "Escriba un nombre de hasta 40 caracteres.";
            else
            {
                s.Nombre = nombre;
                _secciones.Actualizar(s);
                TempData["Exito"] = "Nombre actualizado.";
            }
            return RedirectToAction(nameof(Index), new { seccion = id });
        }

        // Borra la sección y todas sus fotos
        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult EliminarSeccion(int id)
        {
            var s = _secciones.ObtenerPorId(id);
            if (s == null) return NotFound();
            foreach (var f in _fotos.Buscar(f => f.SeccionId == id))
            {
                _almacen.Borrar(f.Url);
                _fotos.Eliminar(f.Id);
            }
            _secciones.Eliminar(id);
            TempData["Exito"] = $"Sección «{s.Nombre}» eliminada.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost, ValidateAntiForgeryToken]
        [RequestSizeLimit(60 * 1024 * 1024)]
        public async Task<IActionResult> SubirFotos(int seccionId, List<IFormFile>? fotos)
        {
            var seccion = _secciones.ObtenerPorId(seccionId);
            if (seccion == null) return NotFound();
            if (fotos == null || fotos.Count == 0)
            {
                TempData["Error"] = "Seleccione al menos una foto.";
                return RedirectToAction(nameof(Index), new { seccion = seccionId });
            }

            int subidas = 0;
            var errores = new List<string>();
            foreach (var archivo in fotos.Take(12))
            {
                if (AlmacenFotos.Validar(archivo) is string error)
                {
                    errores.Add($"{archivo.FileName}: {error}");
                    continue;
                }
                _fotos.Agregar(new GaleriaFoto
                {
                    SeccionId = seccionId,
                    Url = await _almacen.GuardarAsync(archivo, "galeria"),
                    Titulo = seccion.Nombre
                });
                subidas++;
            }
            if (subidas > 0) TempData["Exito"] = $"{subidas} foto(s) agregada(s) a «{seccion.Nombre}».";
            if (errores.Any()) TempData["Error"] = string.Join(" ", errores);
            return RedirectToAction(nameof(Index), new { seccion = seccionId });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult EliminarFoto(int id)
        {
            var f = _fotos.ObtenerPorId(id);
            if (f == null) return NotFound();
            _almacen.Borrar(f.Url);
            _fotos.Eliminar(id);
            TempData["Exito"] = "Foto eliminada.";
            return RedirectToAction(nameof(Index), new { seccion = f.SeccionId });
        }
    }

    [Area("Admin")]
    public class CalendarioController : Controller
    {
        private readonly IRepository<ClaseHorario> _clases;

        public CalendarioController(IRepository<ClaseHorario> clases) => _clases = clases;

        // editar = Id de la clase que se abre en el formulario.
        // dia + hora = se tocó un espacio vacío de la cuadrícula: el formulario se llena con ese día y hora.
        public IActionResult Index(int? editar, DayOfWeek? dia, int? hora)
        {
            var vm = new CalendarioVM { Clases = _clases.ObtenerTodos().ToList() };
            if (editar.HasValue && _clases.ObtenerPorId(editar.Value) is { } clase)
                vm.Form = Copia(clase);
            else
            {
                var (color, premium) = ClaseHorario.Estilo("Funcionales");
                vm.Form = new ClaseHorario
                {
                    Disciplina = "Funcionales",
                    Dia = dia ?? DayOfWeek.Monday,
                    Hora = new TimeSpan(Math.Clamp(hora ?? 18, vm.HoraInicio, vm.HoraFin - 1), 0, 0),
                    Color = color,
                    SoloPremium = premium
                };
            }
            return View(vm);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult Guardar([Bind(Prefix = "Form")] ClaseHorario clase)
        {
            clase.Disciplina = clase.Disciplina?.Trim() ?? "";
            var fin = clase.Hora.Add(TimeSpan.FromMinutes(clase.DuracionMin));
            if (clase.Hora < TimeSpan.FromHours(5) || fin > TimeSpan.FromHours(21))
                ModelState.AddModelError("Form.Hora", "La clase debe estar entre las 5:00 a.m. y las 9:00 p.m.");

            // No puede haber dos clases a la misma hora el mismo día (hay una sola sala)
            var choque = _clases.Buscar(c => c.Id != clase.Id && c.Dia == clase.Dia && c.Hora < fin && clase.Hora < c.Fin).FirstOrDefault();
            if (choque != null)
                ModelState.AddModelError("Form.Hora", $"Choca con {choque.Disciplina} ({Formato.Hora(choque.Hora)}).");

            if (!ModelState.IsValid)
                return View("Index", new CalendarioVM { Clases = _clases.ObtenerTodos().ToList(), Form = clase });

            if (clase.Id > 0)
            {
                if (_clases.ObtenerPorId(clase.Id) == null) return NotFound();
                _clases.Actualizar(clase);
                TempData["Exito"] = $"{clase.Disciplina} del {Formato.Dia(clase.Dia).ToLower()} actualizada.";
            }
            else
            {
                _clases.Agregar(clase);
                TempData["Exito"] = $"{clase.Disciplina} agregada el {Formato.Dia(clase.Dia).ToLower()} a las {Formato.Hora(clase.Hora)} y ya aparece en la página de inicio.";
            }
            return RedirectToAction(nameof(Index), new { editar = clase.Id });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult Eliminar(int id)
        {
            var c = _clases.ObtenerPorId(id);
            if (c == null) return NotFound();
            _clases.Eliminar(id);
            TempData["Exito"] = $"{c.Disciplina} del {Formato.Dia(c.Dia).ToLower()} eliminada.";
            return RedirectToAction(nameof(Index));
        }

        private static ClaseHorario Copia(ClaseHorario c) => new()
        {
            Id = c.Id, Disciplina = c.Disciplina, Dia = c.Dia, Hora = c.Hora,
            DuracionMin = c.DuracionMin, Color = c.Color, SoloPremium = c.SoloPremium
        };
    }
}
