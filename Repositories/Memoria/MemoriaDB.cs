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
            _tablas[typeof(GaleriaSeccion)] = new List<GaleriaSeccion>();
            _tablas[typeof(GaleriaFoto)] = new List<GaleriaFoto>();
            _tablas[typeof(ClaseHorario)] = new List<ClaseHorario>();
            _tablas[typeof(NotaCliente)] = new List<NotaCliente>();
            _tablas[typeof(RutinaPlantilla)] = new List<RutinaPlantilla>();

            DatosSemilla.Cargar(this);

            // Las sesiones de los planes y de la biblioteca comparten numeración
            var sesiones = Tabla<PlanEntrenamiento>().SelectMany(p => p.Sesiones)
                .Concat(Tabla<RutinaPlantilla>().SelectMany(r => r.Sesiones)).ToList();
            _ultimoIdSesion = sesiones.Select(s => s.Id).DefaultIfEmpty(0).Max();
            _ultimoIdItem = sesiones.SelectMany(s => s.Ejercicios).Select(e => e.Id).DefaultIfEmpty(0).Max();
        }

        public List<T> Tabla<T>() where T : EntidadBase => (List<T>)_tablas[typeof(T)];

        public int SiguienteId<T>() where T : EntidadBase =>
            Tabla<T>().Select(x => x.Id).DefaultIfEmpty(0).Max() + 1;

        public int SiguienteIdSesion() => ++_ultimoIdSesion;
        public int SiguienteIdItem() => ++_ultimoIdItem;
    }
}