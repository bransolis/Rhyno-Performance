using System.ComponentModel.DataAnnotations;

namespace RhynoPerformance.Models.Entidades
{
    // Todas las entidades tienen Id. Cuando pasen a base de datos,
    // EF Core usará esta propiedad como llave primaria.
    public abstract class EntidadBase
    {
        public int Id { get; set; }
    }

    public enum TipoMembresia
    {
        [Display(Name = "Básico")] Basico,
        [Display(Name = "Premium")] Premium,
        [Display(Name = "Menor de edad")] Menor
    }

    public enum EstadoCliente
    {
        [Display(Name = "Activo")] Activo,
        [Display(Name = "Inactivo")] Inactivo,
        [Display(Name = "Pago pendiente")] PagoPendiente
    }

    public enum Dificultad
    {
        [Display(Name = "Principiante")] Principiante,
        [Display(Name = "Intermedio")] Intermedio,
        [Display(Name = "Avanzado")] Avanzado
    }
}