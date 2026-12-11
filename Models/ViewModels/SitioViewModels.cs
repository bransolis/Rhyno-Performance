using RhynoPerformance.Models.Entidades;

namespace RhynoPerformance.Models.ViewModels
{
    // ================= ADMIN · CONTENIDO DE LA PÁGINA =================

    public class GaleriaAdminVM
    {
        public List<(GaleriaSeccion Seccion, int Fotos)> Secciones { get; set; } = new();
        public GaleriaSeccion? Actual { get; set; }
        public List<GaleriaFoto> Fotos { get; set; } = new();
    }

    public class CalendarioVM
    {
        public List<ClaseHorario> Clases { get; set; } = new();

        // Clase que se está creando o editando en el formulario
        public ClaseHorario Form { get; set; } = new();
        public bool Editando => Form.Id > 0;

        // Horas que se dibujan en la cuadrícula (el gimnasio abre a las 5 a.m. y cierra a las 9 p.m.)
        public int HoraInicio { get; set; } = 5;
        public int HoraFin { get; set; } = 21;

        public static readonly DayOfWeek[] Dias =
        {
            DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday,
            DayOfWeek.Friday, DayOfWeek.Saturday, DayOfWeek.Sunday
        };
    }
}
