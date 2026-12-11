using System.ComponentModel.DataAnnotations;

namespace RhynoPerformance.Models.Entidades
{
    // Catálogo de ejercicios. Los campos calzan con lo que ofrece WorkoutX
    // (GIF, músculo, equipo, dificultad), para conectarlo después.
    public class Ejercicio : EntidadBase
    {
        [Required(ErrorMessage = "El nombre es obligatorio.")]
        [StringLength(80)]
        public string Nombre { get; set; } = "";

        [Required(ErrorMessage = "Seleccione el grupo muscular.")]
        [Display(Name = "Grupo muscular")]
        public string GrupoMuscular { get; set; } = "";

        [Display(Name = "Músculo objetivo")]
        [StringLength(60)]
        public string? MusculoObjetivo { get; set; }

        [Required(ErrorMessage = "Indique el equipo.")]
        public string Equipo { get; set; } = "";

        public Dificultad Dificultad { get; set; } = Dificultad.Principiante;

        [Display(Name = "Series sugeridas")]
        [Range(1, 10, ErrorMessage = "Entre 1 y 10 series.")]
        public int SeriesSugeridas { get; set; } = 3;

        [Display(Name = "Repeticiones sugeridas")]
        [StringLength(20)]
        public string RepeticionesSugeridas { get; set; } = "10-12";

        [Display(Name = "URL del GIF")]
        [Url(ErrorMessage = "La URL no es válida.")]
        public string? GifUrl { get; set; }

        // Video del ejercicio: enlace de YouTube o de un archivo .mp4
        [Display(Name = "URL del video")]
        [Url(ErrorMessage = "La URL no es válida.")]
        public string? VideoUrl { get; set; }

        [StringLength(500)]
        public string? Instrucciones { get; set; }

        public bool Eliminado { get; set; }

        public static readonly string[] Grupos =
            { "Pecho", "Espalda", "Hombros", "Bíceps", "Tríceps", "Piernas", "Glúteos", "Core", "Cardio", "Cuerpo completo" };
    }

    // Plan (rutina) que un entrenador asigna a un cliente.
    // Las sesiones se repiten cada semana durante "Semanas" semanas.
    // El cliente NO tiene días fijos: cada semana debe hacer Sesión 1, Sesión 2, ...
    // el día que pueda. El campo Sesion.Dia queda solo como día sugerido.
    public class PlanEntrenamiento : EntidadBase
    {
        public int ClienteId { get; set; }
        public int EntrenadorId { get; set; }

        [Required(ErrorMessage = "El nombre del plan es obligatorio.")]
        [StringLength(80)]
        public string Nombre { get; set; } = "";

        [StringLength(200)]
        public string? Objetivo { get; set; }

        [Display(Name = "Fecha de inicio")]
        [DataType(DataType.Date)]
        public DateTime FechaInicio { get; set; } = DateTime.Today;

        [Range(1, 52, ErrorMessage = "Entre 1 y 52 semanas.")]
        public int Semanas { get; set; } = 8;

        // false = la rutina se canceló o fue reemplazada por otra (queda en el historial)
        public bool Activo { get; set; } = true;

        // Rutina precreada de la que salió este plan (si se asignó desde la biblioteca)
        public int? PlantillaId { get; set; }

        public List<Sesion> Sesiones { get; set; } = new();

        public DateTime FechaFin => FechaInicio.AddDays(Semanas * 7 - 1);

        // 0 = todavía no empieza; Semanas + 1 = ya terminó
        public int SemanaActual(DateTime hoy)
        {
            if (hoy.Date < FechaInicio.Date) return 0;
            int semana = (hoy.Date - FechaInicio.Date).Days / 7 + 1;
            return Math.Min(semana, Semanas + 1);
        }

        public IEnumerable<Sesion> SesionesDelDia(DayOfWeek dia) => Sesiones.Where(s => s.Dia == dia);

        // Fecha en que empieza una semana del plan (semana 1 = FechaInicio)
        public DateTime InicioSemana(int semana) => FechaInicio.Date.AddDays((semana - 1) * 7);

        // Número de la sesión dentro de la semana: 1, 2, 3... (según el orden del plan)
        public int NumeroSesion(int sesionId) => Sesiones.FindIndex(s => s.Id == sesionId) + 1;

        public EstadoPlan Estado(DateTime hoy) =>
            !Activo ? EstadoPlan.Reemplazada
            : hoy.Date < FechaInicio.Date ? EstadoPlan.Programada
            : hoy.Date > FechaFin.Date ? EstadoPlan.Completada
            : EstadoPlan.EnProgreso;

        public bool SeCruzaCon(PlanEntrenamiento otro) =>
            otro.Id != Id && otro.Activo && FechaInicio.Date <= otro.FechaFin.Date && otro.FechaInicio.Date <= FechaFin.Date;
    }

    public enum EstadoPlan
    {
        [Display(Name = "Programada")] Programada,
        [Display(Name = "En progreso")] EnProgreso,
        [Display(Name = "Completada")] Completada,
        [Display(Name = "Reemplazada")] Reemplazada
    }

    public class Sesion
    {
        public int Id { get; set; }
        public string Codigo { get; set; } = "A";          // A, B, C...
        public string Nombre { get; set; } = "";           // "Pecho y tríceps"
        public DayOfWeek? Dia { get; set; }                // día sugerido (opcional): el cliente no tiene días fijos
        public List<SesionEjercicio> Ejercicios { get; set; } = new();
    }

    public class SesionEjercicio
    {
        public int Id { get; set; }
        public int EjercicioId { get; set; }
        public int Series { get; set; } = 3;
        public string Repeticiones { get; set; } = "10-12";
        public decimal? PesoKg { get; set; }
        public int DescansoSeg { get; set; } = 60;
        public string? Notas { get; set; }
    }

    // Registro de una sesión que el cliente marcó como hecha.
    // Una sesión se puede registrar una vez por semana del plan.
    public class EntrenamientoCompletado : EntidadBase
    {
        public int ClienteId { get; set; }
        public int PlanId { get; set; }
        public int SesionId { get; set; }

        // Semana del plan a la que pertenece (1, 2, 3...)
        public int Semana { get; set; }

        // Día real en que entrenó
        public DateTime Fecha { get; set; }
        public List<int> EjerciciosHechos { get; set; } = new();   // Ids de SesionEjercicio

        // Lo que el cliente anota al terminar
        public string? Sensacion { get; set; }                     // "Con energía", "Normal", ...

        [StringLength(500)]
        public string? Nota { get; set; }

        public int DuracionSeg { get; set; }
        public int TotalRepeticiones { get; set; }

        public static readonly string[] Sensaciones = { "Con energía", "Normal", "Cansado/a", "Con molestia" };
    }

    // Avance físico registrado por el entrenador.
    public class Medicion : EntidadBase
    {
        public int ClienteId { get; set; }

        [DataType(DataType.Date)]
        public DateTime Fecha { get; set; } = DateTime.Today;

        [Display(Name = "Peso (kg)")]
        [Required(ErrorMessage = "El peso es obligatorio.")]
        [Range(20, 300, ErrorMessage = "Peso entre 20 y 300 kg.")]
        public decimal PesoKg { get; set; }

        [Display(Name = "% de grasa")]
        [Range(2, 70, ErrorMessage = "Porcentaje entre 2 y 70.")]
        public decimal? GrasaPct { get; set; }

        [Display(Name = "Cintura (cm)")]
        [Range(30, 250, ErrorMessage = "Cintura entre 30 y 250 cm.")]
        public decimal? CinturaCm { get; set; }

        [Display(Name = "% de músculo")]
        [Range(10, 70, ErrorMessage = "Porcentaje entre 10 y 70.")]
        public decimal? MusculoPct { get; set; }

        [StringLength(200)]
        public string? Notas { get; set; }

        public int? EntrenadorId { get; set; }
    }
}