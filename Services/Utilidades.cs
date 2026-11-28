using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Reflection;
using RhynoPerformance.Models.Entidades;

namespace RhynoPerformance.Services
{
    // Usuario conectado. Sin login: el entrenador es Francini (1) y el cliente es María (1).
    // Cuando haya login, se lee de la cookie "rhino-demo" ("Rol|Id").
    public static class UsuarioDemo
    {
        public const string Cookie = "rhino-demo";
        private static IHttpContextAccessor? _http;

        public static void Configurar(IHttpContextAccessor http) => _http = http;

        public static (string Rol, int Id)? Actual
        {
            get
            {
                var valor = _http?.HttpContext?.Request.Cookies[Cookie];
                if (string.IsNullOrEmpty(valor)) return null;
                var partes = valor.Split('|');
                return partes.Length == 2 && int.TryParse(partes[1], out var id) ? (partes[0], id) : null;
            }
        }

        public static int EntrenadorId => Actual is { Rol: "Coach" } a ? a.Id : 1;   // sin login: Francini
        public static int ClienteId => Actual is { Rol: "Miembro" } a ? a.Id : 1;    // sin login: María
    }

    public static class Membresias
    {
        public static decimal Precio(TipoMembresia m) => m switch
        {
            TipoMembresia.Premium => 30000m,
            TipoMembresia.Menor => 23500m,
            _ => 26000m
        };

        public static string Color(TipoMembresia m) => m switch
        {
            TipoMembresia.Premium => "orange",
            TipoMembresia.Menor => "purple",
            _ => "cyan"
        };
    }

    public static class Formato
    {
        private static readonly CultureInfo Cr = new("es-CR");

        public static string Colones(decimal monto) =>
            "₡" + monto.ToString("#,0", CultureInfo.InvariantCulture).Replace(",", ".");

        public static string Fecha(DateTime f) => f.ToString("d MMM yyyy", Cr).Replace(".", "");
        public static string FechaCorta(DateTime f) => f.ToString("d MMM", Cr).Replace(".", "");

        public static string Dia(DayOfWeek d) => Cr.TextInfo.ToTitleCase(Cr.DateTimeFormat.GetDayName(d));
        public static string DiaCorto(DayOfWeek d) => Dia(d)[..3];

        public static string Kg(decimal? valor) => valor.HasValue ? $"{valor.Value.ToString("0.#", CultureInfo.InvariantCulture)} kg" : "—";
        public static string Num(decimal? valor, string sufijo = "") =>
            valor.HasValue ? valor.Value.ToString("0.#", CultureInfo.InvariantCulture) + sufijo : "—";

        public static int Edad(DateTime? nacimiento)
        {
            if (nacimiento == null) return 0;
            var hoy = DateTime.Today;
            int edad = hoy.Year - nacimiento.Value.Year;
            if (nacimiento.Value.Date > hoy.AddYears(-edad)) edad--;
            return edad;
        }

        // Texto del [Display(Name = "...")] de un enum
        public static string Nombre(Enum valor) =>
            valor.GetType().GetMember(valor.ToString()).FirstOrDefault()?
                 .GetCustomAttribute<DisplayAttribute>()?.GetName() ?? valor.ToString();

        public static string ColorEstado(EstadoCliente e) => e switch
        {
            EstadoCliente.Activo => "green",
            EstadoCliente.PagoPendiente => "yellow",
            _ => "red"
        };

        // "50687654321" para wa.me
        public static string WhatsApp(string telefono) => "506" + new string(telefono.Where(char.IsDigit).ToArray());
    }

    // Indicadores de cumplimiento del plan (riesgo 5 del documento: fórmula documentada).
    //   Programados  = sesiones del plan cuyo día ya pasó (desde el inicio hasta ayer)
    //                  + las de hoy que ya se completaron.
    //   Cumplimiento = completados / programados × 100 (máximo 100).
    //   Racha        = sesiones programadas seguidas que se completaron, contando hacia atrás.
    public static class CalculadoraCumplimiento
    {
        public static int Programados(PlanEntrenamiento plan, IEnumerable<EntrenamientoCompletado> hechos, DateTime hoy)
        {
            var fin = Min(hoy.AddDays(-1), plan.FechaFin);
            int total = 0;
            for (var d = plan.FechaInicio.Date; d <= fin; d = d.AddDays(1))
                total += plan.SesionesDelDia(d.DayOfWeek).Count();
            total += hechos.Count(h => h.PlanId == plan.Id && h.Fecha.Date == hoy.Date);
            return total;
        }

        public static int Completados(PlanEntrenamiento plan, IEnumerable<EntrenamientoCompletado> hechos) =>
            hechos.Count(h => h.PlanId == plan.Id);

        public static int Porcentaje(PlanEntrenamiento plan, IEnumerable<EntrenamientoCompletado> hechos, DateTime hoy)
        {
            var lista = hechos.ToList();
            int programados = Programados(plan, lista, hoy);
            if (programados == 0) return 0;
            return (int)Math.Round(Math.Min(100.0, Completados(plan, lista) * 100.0 / programados));
        }

        public static int Racha(PlanEntrenamiento plan, IEnumerable<EntrenamientoCompletado> hechos, DateTime hoy)
        {
            var hechosSet = hechos.Where(h => h.PlanId == plan.Id).Select(h => (h.SesionId, h.Fecha.Date)).ToHashSet();
            int racha = 0;
            for (var d = Min(hoy, plan.FechaFin); d >= plan.FechaInicio.Date; d = d.AddDays(-1))
                foreach (var s in plan.SesionesDelDia(d.DayOfWeek))
                {
                    bool hecho = hechosSet.Contains((s.Id, d));
                    if (d == hoy.Date && !hecho) continue;   // hoy todavía tiene tiempo
                    if (!hecho) return racha;
                    racha++;
                }
            return racha;
        }

        private static DateTime Min(DateTime a, DateTime b) => a < b ? a.Date : b.Date;
    }
}