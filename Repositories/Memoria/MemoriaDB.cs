using RhynoPerformance.Models.Entidades;

namespace RhynoPerformance.Repositories.Memoria
{
    // "Base de datos" en memoria con los datos quemados.
    // Se registra como Singleton: los cambios duran mientras la app esté corriendo
    // y se pierden al reiniciarla.
    public class MemoriaDb
    {
        private readonly Dictionary<Type, object> _tablas = new();
        private int _ultimoIdSesion;
        private int _ultimoIdItem;

        public object Candado { get; } = new();

        public MemoriaDb()
        {
            _tablas[typeof(Cliente)] = new List<Cliente>();
            _tablas[typeof(Entrenador)] = new List<Entrenador>();
            _tablas[typeof(Ejercicio)] = new List<Ejercicio>();
            _tablas[typeof(PlanEntrenamiento)] = new List<PlanEntrenamiento>();
            _tablas[typeof(EntrenamientoCompletado)] = new List<EntrenamientoCompletado>();
            _tablas[typeof(Medicion)] = new List<Medicion>();

            DatosSemilla.Cargar(this);

            var planes = Tabla<PlanEntrenamiento>();
            _ultimoIdSesion = planes.SelectMany(p => p.Sesiones).Select(s => s.Id).DefaultIfEmpty(0).Max();
            _ultimoIdItem = planes.SelectMany(p => p.Sesiones).SelectMany(s => s.Ejercicios).Select(e => e.Id).DefaultIfEmpty(0).Max();
        }

        public List<T> Tabla<T>() where T : EntidadBase => (List<T>)_tablas[typeof(T)];

        public int SiguienteId<T>() where T : EntidadBase =>
            Tabla<T>().Select(x => x.Id).DefaultIfEmpty(0).Max() + 1;

        public int SiguienteIdSesion() => ++_ultimoIdSesion;
        public int SiguienteIdItem() => ++_ultimoIdItem;
    }
}