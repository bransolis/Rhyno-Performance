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

        [StringLength(500)]
        public string? Instrucciones { get; set; }

        public bool Eliminado { get; set; }

        public static readonly string[] Grupos =
            { "Pecho", "Espalda", "Hombros", "Bíceps", "Tríceps", "Piernas", "Glúteos", "Core", "Cardio", "Cuerpo completo" };
    }

    // Plan (rutina) que un entrenador asigna a un cliente.
    // Las sesiones se repiten cada semana durante "Semanas" semanas.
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

        public bool Activo { get; set; } = true;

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
    }

    public class Sesion
    {
        public int Id { get; set; }
        public string Codigo { get; set; } = "A";          // A, B, C...
        public string Nombre { get; set; } = "";           // "Pecho y tríceps"
        public DayOfWeek Dia { get; set; }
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
    public class EntrenamientoCompletado : EntidadBase
    {
        public int ClienteId { get; set; }
        public int PlanId { get; set; }
        public int SesionId { get; set; }
        public DateTime Fecha { get; set; }
        public List<int> EjerciciosHechos { get; set; } = new();   // Ids de SesionEjercicio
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

        [StringLength(200)]
        public string? Notas { get; set; }

        public int? EntrenadorId { get; set; }
    }
}