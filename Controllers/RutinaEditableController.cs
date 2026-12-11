using Microsoft.AspNetCore.Mvc;
using RhynoPerformance.Models.Entidades;
using RhynoPerformance.Services;

namespace RhynoPerformance.Controllers
{
    // Acciones comunes para armar las sesiones de una rutina (agregar, renombrar, ordenar,
    // editar ejercicios...). La heredan la biblioteca de rutinas y las rutinas de los clientes:
    // cada una dice de dónde salen las sesiones y cómo se guardan.
    public abstract class RutinaEditableController : Controller
    {
        protected readonly EditorSesiones Editor;
        protected readonly Repositories.IRepository<Ejercicio> EjerciciosRepo;

        protected RutinaEditableController(EditorSesiones editor, Repositories.IRepository<Ejercicio> ejercicios)
        {
            Editor = editor;
            EjerciciosRepo = ejercicios;
        }

        // null = la rutina no existe o no le pertenece al usuario
        protected abstract List<Sesion>? SesionesEditables(int id);
        protected abstract void Guardar(int id);

        private IActionResult Volver(int id, int? sesionId = null) =>
            Redirect(Url.Action("Editar", new { id }) + (sesionId.HasValue ? $"#sesion-{sesionId}" : "#sesiones"));

        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult AgregarSesion(int id, string? nombre, DayOfWeek? dia)
        {
            var sesiones = SesionesEditables(id);
            if (sesiones == null) return NotFound();
            if (string.IsNullOrWhiteSpace(nombre) || nombre.Length > 60)
            {
                TempData["Error"] = "Escriba el nombre de la sesión (ej.: Pecho y tríceps).";
                return Volver(id);
            }
            var s = Editor.AgregarSesion(sesiones, nombre, dia);
            Guardar(id);
            return Volver(id, s.Id);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult RenombrarSesion(int id, int sesionId, string? nombre, DayOfWeek? dia)
        {
            var sesiones = SesionesEditables(id);
            if (sesiones == null) return NotFound();
            if (string.IsNullOrWhiteSpace(nombre) || nombre.Length > 60)
                TempData["Error"] = "El nombre de la sesión no puede quedar vacío.";
            else
            {
                Editor.RenombrarSesion(sesiones, sesionId, nombre, dia);
                Guardar(id);
            }
            return Volver(id, sesionId);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult MoverSesion(int id, int sesionId, int direccion)
        {
            var sesiones = SesionesEditables(id);
            if (sesiones == null) return NotFound();
            Editor.MoverSesion(sesiones, sesionId, Math.Sign(direccion));
            Guardar(id);
            return Volver(id, sesionId);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult EliminarSesion(int id, int sesionId)
        {
            var sesiones = SesionesEditables(id);
            if (sesiones == null) return NotFound();
            Editor.EliminarSesion(sesiones, sesionId);
            Guardar(id);
            TempData["Exito"] = "Sesión eliminada.";
            return Volver(id);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult AgregarEjercicio(int id, int sesionId, int ejercicioId, int series, string? repeticiones, decimal? pesoKg, int descansoSeg = 60, string? notas = null)
        {
            var sesiones = SesionesEditables(id);
            if (sesiones == null) return NotFound();
            if (EjerciciosRepo.ObtenerPorId(ejercicioId) is not { Eliminado: false })
                TempData["Error"] = "Seleccione un ejercicio del catálogo.";
            else if (EditorSesiones.ValidarEjercicio(series, pesoKg, descansoSeg) is string error)
                TempData["Error"] = error;
            else
            {
                Editor.AgregarEjercicio(sesiones, sesionId, new SesionEjercicio
                {
                    EjercicioId = ejercicioId, Series = series, PesoKg = pesoKg, DescansoSeg = descansoSeg,
                    Repeticiones = string.IsNullOrWhiteSpace(repeticiones) ? "10" : repeticiones.Trim(),
                    Notas = string.IsNullOrWhiteSpace(notas) ? null : notas.Trim()
                });
                Guardar(id);
            }
            return Volver(id, sesionId);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult EditarEjercicio(int id, int sesionId, int itemId, int series, string? repeticiones, decimal? pesoKg, int descansoSeg, string? notas)
        {
            var sesiones = SesionesEditables(id);
            if (sesiones == null) return NotFound();
            if (EditorSesiones.ValidarEjercicio(series, pesoKg, descansoSeg) is string error)
                TempData["Error"] = error;
            else
            {
                Editor.EditarEjercicio(sesiones, sesionId, itemId, series,
                    string.IsNullOrWhiteSpace(repeticiones) ? "10" : repeticiones.Trim(), pesoKg, descansoSeg, notas);
                Guardar(id);
                TempData["Exito"] = "Ejercicio actualizado.";
            }
            return Volver(id, sesionId);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult QuitarEjercicio(int id, int sesionId, int itemId)
        {
            var sesiones = SesionesEditables(id);
            if (sesiones == null) return NotFound();
            Editor.QuitarEjercicio(sesiones, sesionId, itemId);
            Guardar(id);
            return Volver(id, sesionId);
        }
    }
}
