using RhynoPerformance.Models.Entidades;

namespace RhynoPerformance.Models.ViewModels
{
    // ================= PERFIL E HISTORIAL DE UN CLIENTE =================
    // Lo usan el administrador, el entrenador y el propio cliente (cada uno con sus permisos).

    public class PlanHistorialItem
    {
        public PlanEntrenamiento Plan { get; set; } = null!;
        public EstadoPlan Estado { get; set; }
        public int Cumplimiento { get; set; }
        public int SesionesHechas { get; set; }
        public int SemanaActual { get; set; }
        public string? CopiadaDe { get; set; }
    }

    public class EntrenamientoItem
    {
        public EntrenamientoCompletado Registro { get; set; } = null!;
        public string Plan { get; set; } = "";
        public string Sesion { get; set; } = "";
        public int NumeroSesion { get; set; }
        public int TotalEjercicios { get; set; }
    }

    public class PerfilClienteVM
    {
        public Cliente Cliente { get; set; } = null!;
        public Entrenador? Entrenador { get; set; }

        // Rutinas
        public PlanEntrenamiento? PlanActual { get; set; }
        public PlanEntrenamiento? Proximo { get; set; }
        public List<PlanHistorialItem> Planes { get; set; } = new();
        public int Cumplimiento { get; set; }
        public int Racha { get; set; }
        public int TotalEntrenamientos { get; set; }

        // Filtro por meses ("2026-10" → "2026-12"). Sin valor: todo el historial.
        public string? Desde { get; set; }
        public string? Hasta { get; set; }
        public DateTime? DesdeFecha { get; set; }
        public DateTime? HastaFecha { get; set; }
        public bool Filtrado => DesdeFecha.HasValue || HastaFecha.HasValue;
        public string RangoTexto { get; set; } = "Todo el historial";

        public List<Medicion> Mediciones { get; set; } = new();          // dentro del rango
        public List<EntrenamientoItem> Entrenamientos { get; set; } = new();
        public List<NotaCliente> Notas { get; set; } = new();
        public Dictionary<int, Ejercicio> Ejercicios { get; set; } = new();
        public Dictionary<int, Entrenador> Entrenadores { get; set; } = new();

        // Cambios dentro del rango (primera vs. última medición)
        public decimal? CambioPeso { get; set; }
        public decimal? CambioGrasa { get; set; }
        public decimal? CambioMusculo { get; set; }

        // Formularios
        public Medicion NuevaMedicion { get; set; } = new();
        public NotaCliente NuevaNota { get; set; } = new();

        // Quién está viendo: Admin | Coach | Miembro
        public string Rol { get; set; } = "Coach";
        public bool PuedeEditar => Rol == "Coach";
    }

    // ================= REPORTES DEL ADMINISTRADOR =================

    public class ReporteFilaVM
    {
        public Cliente Cliente { get; set; } = null!;
        public string Entrenador { get; set; } = "—";
        public string? RutinaActual { get; set; }
        public int Entrenamientos { get; set; }
        public int Cumplimiento { get; set; }
        public Medicion? Primera { get; set; }
        public Medicion? Ultima { get; set; }
        public decimal? CambioPeso => Primera != null && Ultima != null && Primera != Ultima ? Ultima.PesoKg - Primera.PesoKg : null;
    }

    public class ReportesVM
    {
        public string? Desde { get; set; }
        public string? Hasta { get; set; }
        public string RangoTexto { get; set; } = "";
        public int? EntrenadorId { get; set; }
        public List<Entrenador> EntrenadoresLista { get; set; } = new();
        public List<ReporteFilaVM> Filas { get; set; } = new();
        public int TotalEntrenamientos => Filas.Sum(f => f.Entrenamientos);
        public int ClientesActivos { get; set; }
        public int NuevosClientes { get; set; }
        public int CumplimientoPromedio { get; set; }
        public int ConMedicion => Filas.Count(f => f.Ultima != null);
        public List<(string Mes, int Entrenamientos)> PorMes { get; set; } = new();
    }

    // ================= BIBLIOTECA DE RUTINAS (ENTRENADOR) =================

    public class BibliotecaVM
    {
        public string Vista { get; set; } = "mias";            // mias | gimnasio
        public string? Categoria { get; set; }
        public string? Q { get; set; }
        public List<RutinaPlantilla> Rutinas { get; set; } = new();
        public int TotalMias { get; set; }
        public int TotalGimnasio { get; set; }
        public Dictionary<int, int> VecesAsignada { get; set; } = new();
        public HashSet<int> YaCopiadas { get; set; } = new();
    }

    public class EditorRutinaVM
    {
        // Una de las dos: rutina de la biblioteca o rutina asignada a un cliente
        public RutinaPlantilla? Plantilla { get; set; }
        public PlanEntrenamiento? Plan { get; set; }
        public Cliente? Cliente { get; set; }
        public List<Sesion> Sesiones => Plantilla?.Sesiones ?? Plan!.Sesiones;
        public string Controlador => Plantilla != null ? "Rutinas" : "Planes";
        public int Id => Plantilla?.Id ?? Plan!.Id;
        public bool SoloLectura { get; set; }
        public Dictionary<int, Ejercicio> Ejercicios { get; set; } = new();
        public List<Ejercicio> Catalogo { get; set; } = new();
        public List<(bool Ok, string Texto)> Validaciones { get; set; } = new();
        public HashSet<int> SesionesConRegistro { get; set; } = new();
    }

    public class AsignarRutinaVM
    {
        public int? PlantillaId { get; set; }
        public RutinaPlantilla? Plantilla { get; set; }
        public int ClienteId { get; set; }
        public string Nombre { get; set; } = "";
        public string? Objetivo { get; set; }
        public int Semanas { get; set; } = 8;

        // hoy | alTerminar | fecha
        public string Inicio { get; set; } = "alTerminar";
        public DateTime Fecha { get; set; } = DateTime.Today;

        public List<Cliente> Clientes { get; set; } = new();
        public List<RutinaPlantilla> Plantillas { get; set; } = new();
        public Dictionary<int, PlanEntrenamiento?> UltimaPorCliente { get; set; } = new();
    }
}
