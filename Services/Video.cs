using System.Text.RegularExpressions;

namespace RhynoPerformance.Services
{
    // Convierte el enlace de video de un ejercicio en algo que el navegador pueda reproducir.
    public static class Video
    {
        private static readonly Regex YouTube = new(
            @"(?:youtube\.com/(?:watch\?v=|shorts/|embed/)|youtu\.be/)([A-Za-z0-9_-]{11})",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        // tipo: "youtube" | "archivo" | "" (sin video)
        public static (string Tipo, string Src) Resolver(string? url)
        {
            if (string.IsNullOrWhiteSpace(url)) return ("", "");
            var m = YouTube.Match(url);
            if (m.Success) return ("youtube", $"https://www.youtube-nocookie.com/embed/{m.Groups[1].Value}?rel=0&playsinline=1");
            if (Regex.IsMatch(url, @"\.(mp4|webm|mov)(\?.*)?$", RegexOptions.IgnoreCase)) return ("archivo", url);
            return ("", "");
        }
    }
}
