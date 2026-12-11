namespace RhynoPerformance.Models
{
    public class LandingViewModel
    {
        public List<PlanViewModel> Planes { get; set; } = new();
        public List<EntrenadorViewModel> Entrenadores { get; set; } = new();

        // Fotos generales del gimnasio para el carrusel del inicio
        public List<GaleriaItem> FotosInicio { get; set; } = new();

        // Galería dividida por categorías (las vacías se muestran como "Próximamente")
        public List<GaleriaSeccionVM> Galeria { get; set; } = new();

        // Horario de clases de lunes a domingo
        public List<DiaHorarioVM> Horario { get; set; } = new();

        public int Disciplinas { get; set; }
    }

    public class PlanViewModel
    {
        public string Nombre { get; set; } = "";
        public decimal Precio { get; set; }
        public string Periodo { get; set; } = "";
        public string ColorBadge { get; set; } = "";
        public bool Destacado { get; set; }
        public string? Nota { get; set; }
        public List<string> Beneficios { get; set; } = new();
    }

    public class EntrenadorViewModel
    {
        public string Nombre { get; set; } = "";
        public string Titulo { get; set; } = "";
        public string? Bio { get; set; }
        public string? Foto { get; set; }
        public string Color { get; set; } = "";
        public string? WhatsApp { get; set; }
        public List<string> Especialidades { get; set; } = new();

        public string Iniciales =>
            string.Concat(Nombre.Split(' ', StringSplitOptions.RemoveEmptyEntries).Take(2).Select(p => p[0]));
    }

    public class GaleriaItem
    {
        public string Imagen { get; set; } = "";
        public string Titulo { get; set; } = "";
    }

    public class GaleriaSeccionVM
    {
        public int Id { get; set; }
        public string Nombre { get; set; } = "";
        public string Color { get; set; } = "orange";
        public List<GaleriaItem> Fotos { get; set; } = new();
    }

    public class DiaHorarioVM
    {
        public DayOfWeek Dia { get; set; }
        public string Nombre { get; set; } = "";
        public string Corto { get; set; } = "";
        public string HorarioGimnasio { get; set; } = "";
        public List<ClaseHoraVM> Clases { get; set; } = new();
    }

    public class ClaseHoraVM
    {
        public string Hora { get; set; } = "";
        public string Disciplina { get; set; } = "";
        public string Color { get; set; } = "";
        public bool SoloPremium { get; set; }
        public int DuracionMin { get; set; }
    }
}
