using System.ComponentModel.DataAnnotations;

namespace RhynoPerformance.Models.Entidades
{
    // ===== Contenido de la página pública que administra el gimnasio =====

    // Categoría de la galería: "Sala de pesas", "Clases", "Zona funcional"...
    public class GaleriaSeccion : EntidadBase
    {
        [Required(ErrorMessage = "El nombre de la sección es obligatorio.")]
        [StringLength(40)]
        public string Nombre { get; set; } = "";

        // orange | cyan | purple | yellow (color de la tarjeta en la página)
        public string Color { get; set; } = "orange";

        public int Orden { get; set; }
    }

    public class GaleriaFoto : EntidadBase
    {
        public int SeccionId { get; set; }

        // Ruta pública de la imagen (/img/... o /uploads/galeria/...)
        public string Url { get; set; } = "";

        [StringLength(60)]
        public string? Titulo { get; set; }

        public DateTime Subida { get; set; } = DateTime.Now;
    }

    // Clase fija del horario semanal (Funcionales, Cross, Hyrox...).
    // El administrador la crea, edita o elimina desde el calendario.
    public class ClaseHorario : EntidadBase
    {
        [Required(ErrorMessage = "Indique la clase.")]
        [StringLength(40)]
        public string Disciplina { get; set; } = "";

        [Display(Name = "Día")]
        public DayOfWeek Dia { get; set; } = DayOfWeek.Monday;

        [Display(Name = "Hora de inicio")]
        [DataType(DataType.Time)]
        public TimeSpan Hora { get; set; } = new(18, 0, 0);

        [Display(Name = "Duración (min)")]
        [Range(15, 180, ErrorMessage = "Entre 15 y 180 minutos.")]
        public int DuracionMin { get; set; } = 60;

        // orange | cyan | purple | yellow
        public string Color { get; set; } = "orange";

        [Display(Name = "Solo Plan Premium")]
        public bool SoloPremium { get; set; }

        public TimeSpan Fin => Hora.Add(TimeSpan.FromMinutes(DuracionMin));

        public static readonly string[] Disciplinas =
            { "Funcionales", "Cross", "Hyrox", "Cardio Dance", "Cardio Step" };

        // Color y plan por defecto de cada disciplina
        public static (string Color, bool Premium) Estilo(string disciplina) => disciplina switch
        {
            "Funcionales" or "Cross" => ("orange", true),
            "Hyrox" => ("yellow", true),
            "Cardio Dance" or "Cardio Step" => ("purple", false),
            _ => ("cyan", false)
        };
    }
}
