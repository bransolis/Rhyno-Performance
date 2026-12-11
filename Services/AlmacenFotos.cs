namespace RhynoPerformance.Services
{
    // Guarda las fotos que sube el administrador dentro de wwwroot/uploads/<carpeta>.
    // Devuelve la ruta pública (/uploads/...) que se guarda en la entidad.
    public class AlmacenFotos
    {
        public const long TamanoMaximo = 5 * 1024 * 1024;   // 5 MB
        private static readonly string[] Extensiones = { ".jpg", ".jpeg", ".png", ".webp" };

        private readonly IWebHostEnvironment _env;

        public AlmacenFotos(IWebHostEnvironment env) => _env = env;

        // Devuelve null si el archivo está bien; si no, el mensaje de error.
        public static string? Validar(IFormFile? archivo)
        {
            if (archivo == null || archivo.Length == 0) return "Seleccione una imagen.";
            if (archivo.Length > TamanoMaximo) return "La imagen no puede pesar más de 5 MB.";
            var ext = Path.GetExtension(archivo.FileName).ToLowerInvariant();
            if (!Extensiones.Contains(ext)) return "Use una imagen JPG, PNG o WEBP.";
            if (!archivo.ContentType.StartsWith("image/")) return "El archivo no es una imagen.";
            return null;
        }

        public async Task<string> GuardarAsync(IFormFile archivo, string carpeta)
        {
            var ext = Path.GetExtension(archivo.FileName).ToLowerInvariant();
            var nombre = $"{Guid.NewGuid():N}{ext}";   // nombre nuevo: nunca se usa el del usuario
            var dir = Path.Combine(_env.WebRootPath, "uploads", carpeta);
            Directory.CreateDirectory(dir);
            await using (var destino = File.Create(Path.Combine(dir, nombre)))
                await archivo.CopyToAsync(destino);
            return $"/uploads/{carpeta}/{nombre}";
        }

        // Solo borra archivos que esta clase subió (nunca imágenes de /img)
        public void Borrar(string? url)
        {
            if (string.IsNullOrEmpty(url) || !url.StartsWith("/uploads/")) return;
            var ruta = Path.GetFullPath(Path.Combine(_env.WebRootPath, url.TrimStart('/')));
            var raiz = Path.GetFullPath(Path.Combine(_env.WebRootPath, "uploads"));
            if (ruta.StartsWith(raiz) && File.Exists(ruta)) File.Delete(ruta);
        }
    }
}
