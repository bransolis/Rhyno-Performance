using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using RhynoPerformance.Models;
using RhynoPerformance.Models.Entidades;
using RhynoPerformance.Repositories;
using RhynoPerformance.Services;

namespace RhynoPerformance.Controllers
{
    public class HomeController : Controller
    {
        private readonly IRepository<Entrenador> _entrenadores;
        private readonly IRepository<GaleriaSeccion> _secciones;
        private readonly IRepository<GaleriaFoto> _fotos;
        private readonly IRepository<ClaseHorario> _clases;

        public HomeController(IRepository<Entrenador> entrenadores, IRepository<GaleriaSeccion> secciones,
            IRepository<GaleriaFoto> fotos, IRepository<ClaseHorario> clases)
        {
            _entrenadores = entrenadores;
            _secciones = secciones;
            _fotos = fotos;
            _clases = clases;
        }

        public IActionResult Index()
        {
            var fotos = _fotos.ObtenerTodos().OrderBy(f => f.Id).ToList();
            var clases = _clases.ObtenerTodos().ToList();

            var model = new LandingViewModel
            {
                Planes = new List<PlanViewModel>
                {
                    new() { Nombre = "Plan Básico", Precio = 26000, Periodo = "/mes", ColorBadge = "cyan",
                            Beneficios = {
                                "Área de gimnasio (biomecánica) y cardio",
                                "Uso de máquinas sin límite",
                                "Rutina personalizada que se renueva cada 8 semanas",
                                "Clases de Cardio Dance y Cardio Step" } },

                    new() { Nombre = "Plan Premium", Precio = 30000, Periodo = "/mes", ColorBadge = "orange", Destacado = true,
                            Beneficios = {
                                "Acceso a todas las clases",
                                "Funcionales, Hyrox y Cross",
                                "Cardio Dance y Cardio Step",
                                "Área de gimnasio en todo su horario" } },

                    new() { Nombre = "Menores de edad", Precio = 23500, Periodo = "/mes", ColorBadge = "purple",
                            Nota = "Presentar cédula al ingresar",
                            Beneficios = {
                                "Mismos beneficios del Plan Básico",
                                "Gimnasio, Cardio Dance y Cardio Step",
                                "Rutina personalizada cada 8 semanas" } }
                },

                // Solo los entrenadores que el administrador marcó para mostrarse en el inicio
                Entrenadores = _entrenadores.Buscar(e => !e.Eliminado && e.Activo && e.MostrarEnInicio)
                    .Select(e => new EntrenadorViewModel
                    {
                        Nombre = e.NombreCompleto,
                        Titulo = e.Titulo ?? "Entrenador",
                        Bio = e.Bio,
                        Foto = e.FotoUrl,
                        Color = e.Color,
                        WhatsApp = Formato.WhatsApp(e.Telefono),
                        Especialidades = e.ListaEspecialidades.ToList()
                    }).ToList(),

                FotosInicio = fotos.Select(f => new GaleriaItem { Imagen = f.Url, Titulo = f.Titulo ?? "" }).ToList(),

                Galeria = _secciones.ObtenerTodos().OrderBy(s => s.Orden)
                    .Select(s => new GaleriaSeccionVM
                    {
                        Id = s.Id,
                        Nombre = s.Nombre,
                        Color = s.Color,
                        Fotos = fotos.Where(f => f.SeccionId == s.Id)
                                     .Select(f => new GaleriaItem { Imagen = f.Url, Titulo = f.Titulo ?? s.Nombre }).ToList()
                    })
                    .ToList(),

                Disciplinas = clases.Select(c => c.Disciplina).Distinct().Count() + 1   // + el gimnasio
            };

            // Horario de lunes a domingo
            foreach (var dia in new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday,
                                        DayOfWeek.Friday, DayOfWeek.Saturday, DayOfWeek.Sunday })
            {
                model.Horario.Add(new DiaHorarioVM
                {
                    Dia = dia,
                    Nombre = Formato.Dia(dia),
                    Corto = Formato.DiaCorto(dia),
                    HorarioGimnasio = dia switch
                    {
                        DayOfWeek.Saturday => "8:00 a.m. – 3:00 p.m.",
                        DayOfWeek.Sunday => "8:00 a.m. – 1:00 p.m.",
                        _ => "5:00 a.m. – 9:00 p.m."
                    },
                    Clases = clases.Where(c => c.Dia == dia).OrderBy(c => c.Hora)
                        .Select(c => new ClaseHoraVM
                        {
                            Hora = Formato.Hora(c.Hora),
                            Disciplina = c.Disciplina,
                            Color = c.Color,
                            SoloPremium = c.SoloPremium,
                            DuracionMin = c.DuracionMin
                        }).ToList()
                });
            }

            return View(model);
        }
    }
}
