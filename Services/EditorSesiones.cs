using RhynoPerformance.Models.Entidades;
using RhynoPerformance.Repositories.Memoria;

namespace RhynoPerformance.Services
{
    // Operaciones para armar las sesiones de una rutina. Las usan tanto las rutinas
    // de la biblioteca (RutinaPlantilla) como las asignadas a clientes (PlanEntrenamiento).
    // Con la base en memoria, los Id de sesiones y ejercicios salen de MemoriaDb;
    // con EF Core los generará la base de datos y esta clase solo arma los objetos.
    public class EditorSesiones
    {
        private readonly MemoriaDb _db;

        public EditorSesiones(MemoriaDb db) => _db = db;

        public Sesion AgregarSesion(List<Sesion> sesiones, string nombre, DayOfWeek? dia)
        {
            lock (_db.Candado)
            {
                var usadas = sesiones.Select(s => s.Codigo).ToHashSet();
                var codigo = Enumerable.Range('A', 26).Select(c => ((char)c).ToString()).FirstOrDefault(c => !usadas.Contains(c)) ?? "Z";
                var s = new Sesion { Id = _db.SiguienteIdSesion(), Codigo = codigo, Nombre = nombre.Trim(), Dia = dia };
                sesiones.Add(s);
                return s;
            }
        }

        public void RenombrarSesion(List<Sesion> sesiones, int sesionId, string nombre, DayOfWeek? dia)
        {
            lock (_db.Candado)
                if (sesiones.FirstOrDefault(s => s.Id == sesionId) is { } s)
                {
                    s.Nombre = nombre.Trim();
                    s.Dia = dia;
                }
        }

        // direccion: -1 sube, +1 baja (cambia el número de sesión: Sesión 1, 2, 3...)
        public void MoverSesion(List<Sesion> sesiones, int sesionId, int direccion)
        {
            lock (_db.Candado)
            {
                int i = sesiones.FindIndex(s => s.Id == sesionId), j = i + direccion;
                if (i < 0 || j < 0 || j >= sesiones.Count) return;
                (sesiones[i], sesiones[j]) = (sesiones[j], sesiones[i]);
            }
        }

        public void EliminarSesion(List<Sesion> sesiones, int sesionId)
        {
            lock (_db.Candado) sesiones.RemoveAll(s => s.Id == sesionId);
        }

        public void AgregarEjercicio(List<Sesion> sesiones, int sesionId, SesionEjercicio item)
        {
            lock (_db.Candado)
                if (sesiones.FirstOrDefault(s => s.Id == sesionId) is { } s)
                {
                    item.Id = _db.SiguienteIdItem();
                    s.Ejercicios.Add(item);
                }
        }

        public void EditarEjercicio(List<Sesion> sesiones, int sesionId, int itemId, int series, string repeticiones, decimal? pesoKg, int descansoSeg, string? notas)
        {
            lock (_db.Candado)
                if (sesiones.FirstOrDefault(s => s.Id == sesionId)?.Ejercicios.FirstOrDefault(e => e.Id == itemId) is { } it)
                {
                    it.Series = series;
                    it.Repeticiones = repeticiones;
                    it.PesoKg = pesoKg;
                    it.DescansoSeg = descansoSeg;
                    it.Notas = string.IsNullOrWhiteSpace(notas) ? null : notas.Trim();
                }
        }

        public void QuitarEjercicio(List<Sesion> sesiones, int sesionId, int itemId)
        {
            lock (_db.Candado) sesiones.FirstOrDefault(s => s.Id == sesionId)?.Ejercicios.RemoveAll(e => e.Id == itemId);
        }

        // Copia completa con Id nuevos: al asignar una rutina de la biblioteca a un cliente
        // o al copiar una precreada a "mis rutinas", los cambios no afectan a la original.
        public List<Sesion> Copiar(IEnumerable<Sesion> origen)
        {
            lock (_db.Candado)
                return origen.Select(s => new Sesion
                {
                    Id = _db.SiguienteIdSesion(),
                    Codigo = s.Codigo,
                    Nombre = s.Nombre,
                    Dia = s.Dia,
                    Ejercicios = s.Ejercicios.Select(e => new SesionEjercicio
                    {
                        Id = _db.SiguienteIdItem(),
                        EjercicioId = e.EjercicioId,
                        Series = e.Series,
                        Repeticiones = e.Repeticiones,
                        PesoKg = e.PesoKg,
                        DescansoSeg = e.DescansoSeg,
                        Notas = e.Notas
                    }).ToList()
                }).ToList();
        }

        // Valida los datos de un ejercicio; devuelve el error o null
        public static string? ValidarEjercicio(int series, decimal? pesoKg, int descansoSeg)
        {
            if (series < 1 || series > 10) return "Las series deben estar entre 1 y 10.";
            if (pesoKg is < 0 or > 500) return "El peso debe estar entre 0 y 500 kg.";
            if (descansoSeg < 0 || descansoSeg > 600) return "El descanso debe estar entre 0 y 600 segundos.";
            return null;
        }
    }
}
