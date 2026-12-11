using System.ComponentModel.DataAnnotations;

namespace RhynoPerformance.Models.Entidades
{
    // Nota que el entrenador (o el administrador) deja en el perfil de un cliente:
    // lesiones, preferencias, acuerdos, cosas a vigilar...
    public class NotaCliente : EntidadBase
    {
        public int ClienteId { get; set; }
        public int? EntrenadorId { get; set; }      // null = la escribió el administrador
        public DateTime Fecha { get; set; } = DateTime.Now;

        [Required(ErrorMessage = "Escriba la nota.")]
        [StringLength(500)]
        public string Texto { get; set; } = "";

        // Las importantes se muestran arriba del perfil, resaltadas
        public bool Importante { get; set; }
    }

    // Rutina de la biblioteca: el entrenador la arma una vez y la asigna a varios clientes.
    // EntrenadorId = null → rutina precreada del gimnasio (la ven todos los entrenadores).
    public class RutinaPlantilla : EntidadBase
    {
        public int? EntrenadorId { get; set; }

        [Required(ErrorMessage = "El nombre es obligatorio.")]
        [StringLength(80)]
        public string Nombre { get; set; } = "";

        [Required(ErrorMessage = "Seleccione la categoría.")]
        [Display(Name = "Categoría")]
        public string Categoria { get; set; } = "Cuerpo completo";

        [StringLength(200)]
        public string? Objetivo { get; set; }

        public Dificultad Nivel { get; set; } = Dificultad.Principiante;

        [Display(Name = "Semanas sugeridas")]
        [Range(1, 52, ErrorMessage = "Entre 1 y 52 semanas.")]
        public int Semanas { get; set; } = 8;

        // De qué rutina precreada se copió (para mostrar "copiada de...")
        public int? CopiadaDeId { get; set; }

        public bool Eliminado { get; set; }

        public List<Sesion> Sesiones { get; set; } = new();

        public bool EsDelGimnasio => EntrenadorId == null;
        public int TotalEjercicios => Sesiones.Sum(s => s.Ejercicios.Count);

        public static readonly string[] Categorias =
            { "Glúteo y pierna", "Tren superior", "Cuerpo completo", "Fuerza", "Hipertrofia", "Pérdida de grasa", "Funcional", "Movilidad", "Principiantes" };
    }
}
