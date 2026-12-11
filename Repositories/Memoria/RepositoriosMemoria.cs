using RhynoPerformance.Models.Entidades;

namespace RhynoPerformance.Repositories.Memoria
{
    public class RepositorioMemoria<T> : IRepository<T> where T : EntidadBase
    {
        protected readonly MemoriaDb Db;

        public RepositorioMemoria(MemoriaDb db) => Db = db;

        protected List<T> Tabla => Db.Tabla<T>();

        public IEnumerable<T> ObtenerTodos()
        {
            lock (Db.Candado) return Tabla.ToList();
        }

        public T? ObtenerPorId(int id)
        {
            lock (Db.Candado) return Tabla.FirstOrDefault(x => x.Id == id);
        }

        public IEnumerable<T> Buscar(Func<T, bool> filtro)
        {
            lock (Db.Candado) return Tabla.Where(filtro).ToList();
        }

        public virtual void Agregar(T entidad)
        {
            lock (Db.Candado)
            {
                entidad.Id = Db.SiguienteId<T>();
                Tabla.Add(entidad);
            }
        }

        public void Actualizar(T entidad)
        {
            lock (Db.Candado)
            {
                int i = Tabla.FindIndex(x => x.Id == entidad.Id);
                if (i >= 0) Tabla[i] = entidad;
            }
        }

        public void Eliminar(int id)
        {
            lock (Db.Candado) Tabla.RemoveAll(x => x.Id == id);
        }
    }

    public class PlanRepositoryMemoria : RepositorioMemoria<PlanEntrenamiento>, IPlanRepository
    {
        public PlanRepositoryMemoria(MemoriaDb db) : base(db) { }

        // Un cliente puede tener varias rutinas: la en curso, las programadas a futuro y el historial.
        // Que no se crucen las fechas lo valida el controlador antes de guardar.
        public PlanEntrenamiento? ObtenerActivoPorCliente(int clienteId)
        {
            var hoy = DateTime.Today;
            lock (Db.Candado)
            {
                var vigentes = Tabla.Where(p => p.ClienteId == clienteId && p.Activo).ToList();
                return vigentes.FirstOrDefault(p => p.FechaInicio.Date <= hoy && p.FechaFin.Date >= hoy)
                    ?? vigentes.Where(p => p.FechaInicio.Date > hoy).OrderBy(p => p.FechaInicio).FirstOrDefault();
            }
        }

        public IEnumerable<PlanEntrenamiento> ObtenerPorCliente(int clienteId)
        {
            lock (Db.Candado) return Tabla.Where(p => p.ClienteId == clienteId).OrderByDescending(p => p.FechaInicio).ToList();
        }

        public IEnumerable<PlanEntrenamiento> ObtenerPorEntrenador(int entrenadorId)
        {
            lock (Db.Candado) return Tabla.Where(p => p.EntrenadorId == entrenadorId).ToList();
        }

        public bool EjercicioEnUso(int ejercicioId)
        {
            lock (Db.Candado)
                return Tabla.Where(p => p.Activo)
                            .SelectMany(p => p.Sesiones)
                            .SelectMany(s => s.Ejercicios)
                            .Any(e => e.EjercicioId == ejercicioId);
        }

        public void AgregarSesion(int planId, Sesion sesion)
        {
            lock (Db.Candado)
            {
                var plan = Tabla.FirstOrDefault(p => p.Id == planId);
                if (plan == null) return;
                sesion.Id = Db.SiguienteIdSesion();
                plan.Sesiones.Add(sesion);
            }
        }

        public void EliminarSesion(int planId, int sesionId)
        {
            lock (Db.Candado)
                Tabla.FirstOrDefault(p => p.Id == planId)?.Sesiones.RemoveAll(s => s.Id == sesionId);
        }

        public void AgregarEjercicioASesion(int planId, int sesionId, SesionEjercicio item)
        {
            lock (Db.Candado)
            {
                var sesion = Tabla.FirstOrDefault(p => p.Id == planId)?.Sesiones.FirstOrDefault(s => s.Id == sesionId);
                if (sesion == null) return;
                item.Id = Db.SiguienteIdItem();
                sesion.Ejercicios.Add(item);
            }
        }

        public void QuitarEjercicioDeSesion(int planId, int sesionId, int itemId)
        {
            lock (Db.Candado)
                Tabla.FirstOrDefault(p => p.Id == planId)?
                     .Sesiones.FirstOrDefault(s => s.Id == sesionId)?
                     .Ejercicios.RemoveAll(e => e.Id == itemId);
        }

        // Lunes primero, domingo al final
        public static int OrdenDia(DayOfWeek? d) => d == null ? 8 : d == DayOfWeek.Sunday ? 7 : (int)d;
    }

    public class EntrenamientoRepositoryMemoria : RepositorioMemoria<EntrenamientoCompletado>, IEntrenamientoRepository
    {
        public EntrenamientoRepositoryMemoria(MemoriaDb db) : base(db) { }

        public IEnumerable<EntrenamientoCompletado> ObtenerPorCliente(int clienteId)
        {
            lock (Db.Candado) return Tabla.Where(e => e.ClienteId == clienteId).OrderBy(e => e.Fecha).ToList();
        }

        public EntrenamientoCompletado? ObtenerDelDia(int clienteId, int sesionId, DateTime fecha)
        {
            lock (Db.Candado)
                return Tabla.FirstOrDefault(e => e.ClienteId == clienteId && e.SesionId == sesionId && e.Fecha.Date == fecha.Date);
        }

        public EntrenamientoCompletado? ObtenerDeSemana(int clienteId, int planId, int sesionId, int semana)
        {
            lock (Db.Candado)
                return Tabla.FirstOrDefault(e => e.ClienteId == clienteId && e.PlanId == planId && e.SesionId == sesionId && e.Semana == semana);
        }
    }

    public class MedicionRepositoryMemoria : RepositorioMemoria<Medicion>, IMedicionRepository
    {
        public MedicionRepositoryMemoria(MemoriaDb db) : base(db) { }

        public IEnumerable<Medicion> ObtenerPorCliente(int clienteId)
        {
            lock (Db.Candado) return Tabla.Where(m => m.ClienteId == clienteId).OrderBy(m => m.Fecha).ToList();
        }
    }
}