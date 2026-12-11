using System.ComponentModel.DataAnnotations;
using RhynoPerformance.Models.Entidades;

namespace RhynoPerformance.Models.ViewModels
{
    // ================= COMPARTIDOS =================

    public class ClienteDetalleVM
    {
        public Cliente Cliente { get; set; } = null!;
        public Entrenador? Entrenador { get; set; }
        public PlanEntrenamiento? Plan { get; set; }
        public int Cumplimiento { get; set; }
        public int Completados { get; set; }
        public int Racha { get; set; }
        public List<Medicion> Mediciones { get; set; } = new();
        public Dictionary<int, Ejercicio> Ejercicios { get; set; } = new();
        public Medicion NuevaMedicion { get; set; } = new();
    }

    public class EjerciciosVM
    {
        public List<Ejercicio> Ejercicios { get; set; } = new();
        public string? Q { get; set; }
        public string? Grupo { get; set; }
        public bool Editable { get; set; }
    }

    // ================= ADMIN =================

    public class AdminDashboardVM
    {
        public int ClientesActivos { get; set; }
        public int PagoPendiente { get; set; }
        public int TotalEntrenadores { get; set; }
        public int TotalEjercicios { get; set; }
        public decimal IngresoMensual { get; set; }
        public Dictionary<TipoMembresia, int> PorMembresia { get; set; } = new();
        public List<Cliente> Recientes { get; set; } = new();
        public List<Cliente> SinEntrenador { get; set; } = new();
        public List<Cliente> ConPagoPendiente { get; set; } = new();
        public List<(Entrenador Entrenador, int Clientes)> Carga { get; set; } = new();
    }

    public class ClienteListaVM
    {
        public List<Cliente> Clientes { get; set; } = new();
        public Dictionary<int, Entrenador> Entrenadores { get; set; } = new();
        public string? Q { get; set; }
        public EstadoCliente? Estado { get; set; }
        public TipoMembresia? Membresia { get; set; }
    }

    public class EntrenadorTarjetaVM
    {
        public Entrenador Entrenador { get; set; } = null!;
        public int Clientes { get; set; }
        public int PlanesActivos { get; set; }
    }

    // ================= ENTRENADOR =================

    public class CoachDashboardVM
    {
        public Entrenador Entrenador { get; set; } = null!;
        public int MisClientes { get; set; }
        public int SinPlan { get; set; }
        public int CumplimientoPromedio { get; set; }
        public int SesionesHoy { get; set; }
        public List<(Cliente Cliente, Sesion Sesion, bool Hecho)> Hoy { get; set; } = new();
        public List<Cliente> ClientesSinPlan { get; set; } = new();
        public List<(Cliente Cliente, PlanEntrenamiento Plan)> PorTerminar { get; set; } = new();
    }

    public class CoachClienteFilaVM
    {
        public Cliente Cliente { get; set; } = null!;
        public PlanEntrenamiento? Plan { get; set; }
        public int Cumplimiento { get; set; }
        public Medicion? UltimaMedicion { get; set; }
    }

    // El entrenador puede editar contacto y objetivos, pero no la membresía ni el estado.
    public class ClienteCoachEditarVM
    {
        public int Id { get; set; }
        public string NombreCompleto { get; set; } = "";

        [Required(ErrorMessage = "El correo es obligatorio.")]
        [EmailAddress(ErrorMessage = "El correo no es válido.")]
        public string Correo { get; set; } = "";

        [Required(ErrorMessage = "El teléfono es obligatorio.")]
        [RegularExpression(@"^\d{4}-?\d{4}$", ErrorMessage = "Use el formato 8888-8888.")]
        [Display(Name = "Teléfono")]
        public string Telefono { get; set; } = "";

        [StringLength(200)]
        public string? Objetivo { get; set; }

        [Display(Name = "Lesiones u observaciones")]
        [StringLength(300)]
        public string? Observaciones { get; set; }
    }

    public class PlanCrearVM
    {
        [Display(Name = "Cliente")]
        [Range(1, int.MaxValue, ErrorMessage = "Seleccione un cliente.")]
        public int ClienteId { get; set; }

        [Required(ErrorMessage = "El nombre del plan es obligatorio.")]
        [StringLength(80)]
        [Display(Name = "Nombre del plan")]
        public string Nombre { get; set; } = "";

        [StringLength(200)]
        public string? Objetivo { get; set; }

        [Display(Name = "Fecha de inicio")]
        [DataType(DataType.Date)]
        public DateTime FechaInicio { get; set; } = DateTime.Today;

        [Range(1, 52, ErrorMessage = "Entre 1 y 52 semanas.")]
        [Display(Name = "Duración (semanas)")]
        public int Semanas { get; set; } = 8;
    }

    public class RutinaEditarVM
    {
        public PlanEntrenamiento Plan { get; set; } = null!;
        public Cliente Cliente { get; set; } = null!;
        public Dictionary<int, Ejercicio> Ejercicios { get; set; } = new();
        public List<Ejercicio> Catalogo { get; set; } = new();
        public List<(bool Ok, string Texto)> Validaciones { get; set; } = new();
        public bool EsValida => Validaciones.All(v => v.Ok);
    }

    // ================= CLIENTE =================

    // Una sesión del plan dentro de una semana. El cliente no tiene días fijos:
    // cada semana hace Sesión 1, Sesión 2, ... el día que pueda.
    public class SesionSemanaItem
    {
        public Sesion Sesion { get; set; } = null!;
        public int Numero { get; set; }                         // 1, 2, 3...
        public EntrenamientoCompletado? Registro { get; set; }  // null = todavía no la hace
        public string Estado { get; set; } = "pendiente";       // hecha | siguiente | pendiente | no-hecha | proxima
    }

    public class MiPlanVM
    {
        public Cliente Cliente { get; set; } = null!;
        public Entrenador? Entrenador { get; set; }
        public PlanEntrenamiento? Plan { get; set; }
        public int SemanaActual { get; set; }

        // Semana que el cliente está viendo (puede ir a semanas anteriores)
        public int SemanaVista { get; set; }
        public DateTime InicioSemanaVista { get; set; }
        public DateTime FinSemanaVista => InicioSemanaVista.AddDays(6);
        public bool EsSemanaActual => SemanaVista == SemanaActual;

        public List<SesionSemanaItem> Sesiones { get; set; } = new();
        public SesionSemanaItem? Siguiente { get; set; }
        public int HechasSemana => Sesiones.Count(s => s.Registro != null);
        public int Cumplimiento { get; set; }
        public int Racha { get; set; }
    }

    public class SesionEntrenamientoVM
    {
        public PlanEntrenamiento Plan { get; set; } = null!;
        public Sesion Sesion { get; set; } = null!;
        public int Numero { get; set; }
        public int Semana { get; set; }            // semana que se está viendo
        public int SemanaActual { get; set; }
        public Dictionary<int, Ejercicio> Ejercicios { get; set; } = new();
        public EntrenamientoCompletado? Registro { get; set; }

        // Solo se entrena (y se registra) en la semana actual del plan
        public bool PuedeEntrenar => Semana == SemanaActual && Semana >= 1 && Semana <= Plan.Semanas;
    }

    public class DiaCalendario
    {
        public DateTime Fecha { get; set; }
        public string Clase { get; set; } = "";   // done | miss | plan | "" (+ today)
    }

    public class ProgresoVM
    {
        public Cliente Cliente { get; set; } = null!;
        public List<Medicion> Mediciones { get; set; } = new();
        public int Cumplimiento { get; set; }
        public int Racha { get; set; }
        public int TotalEntrenamientos { get; set; }
        public List<DiaCalendario> Calendario { get; set; } = new();

        // Filtro por meses
        public string? Desde { get; set; }
        public string? Hasta { get; set; }
        public bool Filtrado => Desde != null || Hasta != null;
        public string RangoTexto { get; set; } = "Todo el historial";
        public int EntrenamientosPeriodo { get; set; }
        public decimal? CambioPeso { get; set; }
        public decimal? CambioGrasa { get; set; }
        public decimal? CambioMusculo { get; set; }
    }

    // "Mis rutinas" del cliente: la actual, las programadas y las anteriores
    public class MisRutinasVM
    {
        public PlanHistorialItem? Actual { get; set; }
        public List<PlanHistorialItem> Proximas { get; set; } = new();
        public List<PlanHistorialItem> Anteriores { get; set; } = new();
        public string? Entrenador { get; set; }
    }
}