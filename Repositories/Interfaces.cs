using RhynoPerformance.Models.Entidades;

namespace RhynoPerformance.Repositories
{
    // Repositorio genérico. Hoy lo implementa la versión en memoria;
    // cuando tengan base de datos, se crea la versión con EF Core
    // y solo se cambia el registro en Program.cs.
    public interface IRepository<T> where T : EntidadBase
    {
        IEnumerable<T> ObtenerTodos();
        T? ObtenerPorId(int id);
        IEnumerable<T> Buscar(Func<T, bool> filtro);
        void Agregar(T entidad);
        void Actualizar(T entidad);
        void Eliminar(int id);
    }

    public interface IPlanRepository : IRepository<PlanEntrenamiento>
    {
        // La rutina en curso del cliente; si no tiene, la próxima programada
        PlanEntrenamiento? ObtenerActivoPorCliente(int clienteId);

        // Todas las rutinas del cliente (historial), de la más reciente a la más antigua
        IEnumerable<PlanEntrenamiento> ObtenerPorCliente(int clienteId);
        IEnumerable<PlanEntrenamiento> ObtenerPorEntrenador(int entrenadorId);
        bool EjercicioEnUso(int ejercicioId);

        void AgregarSesion(int planId, Sesion sesion);
        void EliminarSesion(int planId, int sesionId);
        void AgregarEjercicioASesion(int planId, int sesionId, SesionEjercicio item);
        void QuitarEjercicioDeSesion(int planId, int sesionId, int itemId);
    }

    public interface IEntrenamientoRepository : IRepository<EntrenamientoCompletado>
    {
        IEnumerable<EntrenamientoCompletado> ObtenerPorCliente(int clienteId);
        EntrenamientoCompletado? ObtenerDelDia(int clienteId, int sesionId, DateTime fecha);

        // Registro de una sesión en una semana del plan (cada sesión se hace una vez por semana)
        EntrenamientoCompletado? ObtenerDeSemana(int clienteId, int planId, int sesionId, int semana);
    }

    public interface IMedicionRepository : IRepository<Medicion>
    {
        // Ordenadas de la más antigua a la más reciente
        IEnumerable<Medicion> ObtenerPorCliente(int clienteId);
    }
}