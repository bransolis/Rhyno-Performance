using System.ComponentModel.DataAnnotations;

namespace RhynoPerformance.Models.Entidades
{
    public class Cliente : EntidadBase
    {
        [Required(ErrorMessage = "El nombre es obligatorio.")]
        [StringLength(60)]
        public string Nombre { get; set; } = "";

        [Required(ErrorMessage = "Los apellidos son obligatorios.")]
        [StringLength(80)]
        public string Apellidos { get; set; } = "";

        [Required(ErrorMessage = "El correo es obligatorio.")]
        [EmailAddress(ErrorMessage = "El correo no es válido.")]
        public string Correo { get; set; } = "";

        [Required(ErrorMessage = "El teléfono es obligatorio.")]
        [RegularExpression(@"^\d{4}-?\d{4}$", ErrorMessage = "Use el formato 8888-8888.")]
        [Display(Name = "Teléfono")]
        public string Telefono { get; set; } = "";

        [Display(Name = "Fecha de nacimiento")]
        [DataType(DataType.Date)]
        public DateTime? FechaNacimiento { get; set; }

        [Display(Name = "Membresía")]
        public TipoMembresia Membresia { get; set; } = TipoMembresia.Basico;

        public EstadoCliente Estado { get; set; } = EstadoCliente.Activo;

        [Display(Name = "Fecha de ingreso")]
        [DataType(DataType.Date)]
        public DateTime FechaIngreso { get; set; } = DateTime.Today;

        [Display(Name = "Entrenador asignado")]
        public int? EntrenadorId { get; set; }

        [StringLength(200)]
        public string? Objetivo { get; set; }

        [Display(Name = "Lesiones u observaciones")]
        [StringLength(300)]
        public string? Observaciones { get; set; }

        // Eliminación lógica: el registro no se borra, solo se oculta.
        public bool Eliminado { get; set; }

        public string NombreCompleto => $"{Nombre} {Apellidos}";
        public string Iniciales => $"{Inicial(Nombre)}{Inicial(Apellidos)}";

        internal static string Inicial(string texto) =>
            string.IsNullOrWhiteSpace(texto) ? "" : texto.Trim()[0].ToString().ToUpper();
    }

    public class Entrenador : EntidadBase
    {
        [Required(ErrorMessage = "El nombre es obligatorio.")]
        [StringLength(60)]
        public string Nombre { get; set; } = "";

        [Required(ErrorMessage = "Los apellidos son obligatorios.")]
        [StringLength(80)]
        public string Apellidos { get; set; } = "";

        [Required(ErrorMessage = "El correo es obligatorio.")]
        [EmailAddress(ErrorMessage = "El correo no es válido.")]
        public string Correo { get; set; } = "";

        [Required(ErrorMessage = "El teléfono es obligatorio.")]
        [RegularExpression(@"^\d{4}-?\d{4}$", ErrorMessage = "Use el formato 8888-8888.")]
        [Display(Name = "Teléfono")]
        public string Telefono { get; set; } = "";

        [Display(Name = "Título o certificación")]
        [StringLength(120)]
        public string? Titulo { get; set; }

        // Separadas por coma: "Hipertrofia, Adulto mayor, Levantamiento olímpico"
        [StringLength(300)]
        public string? Especialidades { get; set; }

        // orange | cyan | purple | yellow (color del avatar)
        public string Color { get; set; } = "orange";

        public bool Activo { get; set; } = true;
        public bool Eliminado { get; set; }

        // ---- Lo que se muestra en la página pública ----
        // Ruta de la foto subida por el administrador (/uploads/entrenadores/...)
        [Display(Name = "Foto")]
        public string? FotoUrl { get; set; }

        [Display(Name = "Mostrar en la página de inicio")]
        public bool MostrarEnInicio { get; set; } = true;

        [Display(Name = "Descripción corta")]
        [StringLength(240)]
        public string? Bio { get; set; }

        public string NombreCompleto => $"{Nombre} {Apellidos}";
        public string Iniciales => $"{Cliente.Inicial(Nombre)}{Cliente.Inicial(Apellidos)}";

        public IEnumerable<string> ListaEspecialidades =>
            (Especialidades ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    }
}