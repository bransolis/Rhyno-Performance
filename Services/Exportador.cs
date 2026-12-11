using System.Globalization;
using System.Text;
using RhynoPerformance.Models.Entidades;
using RhynoPerformance.Models.ViewModels;

namespace RhynoPerformance.Services
{
    // Genera archivos CSV que Excel abre directamente (separados por ";" y con BOM UTF-8
    // para que respete las tildes en la configuración regional de Costa Rica).
    public static class Exportador
    {
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        public static byte[] HistorialCliente(PerfilClienteVM p)
        {
            var c = p.Cliente;
            var sb = new StringBuilder();
            Fila(sb, "HISTORIAL DE CLIENTE", c.NombreCompleto);
            Fila(sb, "Periodo", p.RangoTexto);
            Fila(sb, "Membresía", Formato.Nombre(c.Membresia), "Estado", Formato.Nombre(c.Estado));
            Fila(sb, "Entrenador/a", p.Entrenador?.NombreCompleto ?? "—", "Cliente desde", Fecha(c.FechaIngreso));
            Fila(sb, "Objetivo", c.Objetivo ?? "—");
            sb.AppendLine();

            Fila(sb, "RUTINAS");
            Fila(sb, "Rutina", "Estado", "Inicio", "Fin", "Semanas", "Sesiones por semana", "Sesiones hechas", "Cumplimiento %");
            foreach (var r in p.Planes)
                Fila(sb, r.Plan.Nombre, Formato.Nombre(r.Estado), Fecha(r.Plan.FechaInicio), Fecha(r.Plan.FechaFin),
                    r.Plan.Semanas.ToString(), r.Plan.Sesiones.Count.ToString(), r.SesionesHechas.ToString(), r.Cumplimiento.ToString());
            sb.AppendLine();

            Fila(sb, "ENTRENAMIENTOS");
            Fila(sb, "Fecha", "Rutina", "Sesión", "Ejercicios hechos", "Duración (min)", "Repeticiones", "Cómo se sintió", "Nota");
            foreach (var e in p.Entrenamientos)
                Fila(sb, Fecha(e.Registro.Fecha), e.Plan, $"Sesión {e.NumeroSesion} · {e.Sesion}",
                    $"{e.Registro.EjerciciosHechos.Count} de {e.TotalEjercicios}", (e.Registro.DuracionSeg / 60).ToString(),
                    e.Registro.TotalRepeticiones.ToString(), e.Registro.Sensacion ?? "", e.Registro.Nota ?? "");
            sb.AppendLine();

            Fila(sb, "MEDICIONES");
            Fila(sb, "Fecha", "Peso (kg)", "% grasa", "% músculo", "Cintura (cm)", "Notas");
            foreach (var m in p.Mediciones)
                Fila(sb, Fecha(m.Fecha), Num(m.PesoKg), Num(m.GrasaPct), Num(m.MusculoPct), Num(m.CinturaCm), m.Notas ?? "");
            sb.AppendLine();

            if (p.Rol != "Miembro")
            {
                Fila(sb, "NOTAS");
                Fila(sb, "Fecha", "Importante", "Nota");
                foreach (var n in p.Notas)
                    Fila(sb, Fecha(n.Fecha), n.Importante ? "Sí" : "", n.Texto);
            }
            return Bytes(sb);
        }

        public static byte[] ResumenClientes(ReportesVM r)
        {
            var sb = new StringBuilder();
            Fila(sb, "Periodo", r.RangoTexto);
            Fila(sb, "Cliente", "Correo", "Teléfono", "Membresía", "Estado", "Entrenador/a", "Rutina actual",
                "Entrenamientos en el periodo", "Cumplimiento %", "Peso inicial", "Peso final", "Cambio de peso",
                "% grasa final", "% músculo final", "Cliente desde");
            foreach (var f in r.Filas)
                Fila(sb, f.Cliente.NombreCompleto, f.Cliente.Correo, f.Cliente.Telefono, Formato.Nombre(f.Cliente.Membresia),
                    Formato.Nombre(f.Cliente.Estado), f.Entrenador, f.RutinaActual ?? "Sin rutina", f.Entrenamientos.ToString(),
                    f.Cumplimiento.ToString(), Num(f.Primera?.PesoKg), Num(f.Ultima?.PesoKg), Num(f.CambioPeso),
                    Num(f.Ultima?.GrasaPct), Num(f.Ultima?.MusculoPct), Fecha(f.Cliente.FechaIngreso));
            return Bytes(sb);
        }

        public static byte[] Entrenamientos(IEnumerable<(Cliente Cliente, EntrenamientoItem Item)> filas)
        {
            var sb = new StringBuilder();
            Fila(sb, "Fecha", "Cliente", "Rutina", "Sesión", "Ejercicios hechos", "Duración (min)", "Repeticiones", "Cómo se sintió", "Nota");
            foreach (var (c, e) in filas)
                Fila(sb, Fecha(e.Registro.Fecha), c.NombreCompleto, e.Plan, $"Sesión {e.NumeroSesion} · {e.Sesion}",
                    $"{e.Registro.EjerciciosHechos.Count} de {e.TotalEjercicios}", (e.Registro.DuracionSeg / 60).ToString(),
                    e.Registro.TotalRepeticiones.ToString(), e.Registro.Sensacion ?? "", e.Registro.Nota ?? "");
            return Bytes(sb);
        }

        public static byte[] Mediciones(IEnumerable<(Cliente Cliente, Medicion Medicion)> filas)
        {
            var sb = new StringBuilder();
            Fila(sb, "Fecha", "Cliente", "Peso (kg)", "% grasa", "% músculo", "Cintura (cm)", "Notas");
            foreach (var (c, m) in filas)
                Fila(sb, Fecha(m.Fecha), c.NombreCompleto, Num(m.PesoKg), Num(m.GrasaPct), Num(m.MusculoPct), Num(m.CinturaCm), m.Notas ?? "");
            return Bytes(sb);
        }

        public static string NombreArchivo(string texto) =>
            new string(texto.Normalize(NormalizationForm.FormD)
                .Where(ch => CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark)
                .Select(ch => char.IsLetterOrDigit(ch) ? char.ToLowerInvariant(ch) : '-').ToArray()).Trim('-');

        // ---------- ayudantes ----------
        private static string Fecha(DateTime f) => f.ToString("yyyy-MM-dd", Inv);
        private static string Num(decimal? v) => v.HasValue ? v.Value.ToString("0.##", Inv) : "";

        private static void Fila(StringBuilder sb, params string[] celdas) =>
            sb.AppendLine(string.Join(";", celdas.Select(Celda)));

        // Comillas si hace falta; un "=" o "+" al inicio se neutraliza para que Excel no lo ejecute como fórmula
        private static string Celda(string? v)
        {
            v ??= "";
            if (v.Length > 0 && "=+-@".Contains(v[0]) && !decimal.TryParse(v, NumberStyles.Number, Inv, out _)) v = "'" + v;
            return v.IndexOfAny(new[] { ';', '"', '\n', '\r' }) >= 0 ? "\"" + v.Replace("\"", "\"\"") + "\"" : v;
        }

        private static byte[] Bytes(StringBuilder sb) =>
            Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
    }
}
