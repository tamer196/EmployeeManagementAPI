using System.Linq.Expressions;

namespace EmployeeManagement.DataAccess.Repository
{
    internal static class Paging
    {
        /// <summary>Orders by the requested fields, then by id so pages are stable, and takes one page.</summary>
        public static IQueryable<T> Apply<T>(
            IQueryable<T> source,
            IReadOnlyList<(string Field, bool Descending)> sort,
            IReadOnlyDictionary<string, Expression<Func<T, string>>> sortKeys,
            Expression<Func<T, int>> id,
            int page,
            int pageSize)
        {
            IOrderedQueryable<T>? ordered = null;
            foreach (var (field, descending) in sort)
            {
                var key = sortKeys[field];
                ordered = (ordered, descending) switch
                {
                    (null, false) => source.OrderBy(key),
                    (null, true) => source.OrderByDescending(key),
                    (not null, false) => ordered.ThenBy(key),
                    (not null, true) => ordered.ThenByDescending(key),
                };
            }

            ordered = ordered is null ? source.OrderBy(id) : ordered.ThenBy(id);
            return ordered.Skip((page - 1) * pageSize).Take(pageSize);
        }
    }
}
