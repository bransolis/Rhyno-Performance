using RhynoPerformance.Models.Entidades;
using RhynoPerformance.Models.ViewModels;
using RhynoPerformance.Repositories;

namespace RhynoPerformance.Services
{
    public static class Catalogo
    {
        public static EjerciciosVM Filtrar(IRepository<Ejercicio> repo, string? q, string? grupo, bool editable)
        {
            var lista = repo.Buscar(e => !e.Eliminado);
            if (!string.IsNullOrWhiteSpace(q))
            {
                var t = q.Trim().ToLower();
                lista = lista.Where(e => e.Nombre.ToLower().Contains(t) || (e.MusculoObjetivo ?? "").ToLower().Contains(t) || e.Equipo.ToLower().Contains(t));
            }
            if (!string.IsNullOrWhiteSpace(grupo)) lista = lista.Where(e => e.GrupoMuscular == grupo);
            return new EjerciciosVM { Ejercicios = lista.OrderBy(e => e.GrupoMuscular).ThenBy(e => e.Nombre).ToList(), Q = q, Grupo = grupo, Editable = editable };
        }
    }
}