using Dll.Filters;
using Domain.Models;
using System;
using System.Collections.Generic;
using System.Linq.Expressions;
using System.Text;

namespace Dll.Repository
{
    public interface IMovieRepository : IRepository<Movie, int>
    {
        Task<(List<Movie> Items, int TotalCount)> SearchByFilterAsync(
            Expression<Func<Movie, bool>> predicate,
            int page,
            int pageSize);

        Task<List<Movie>> GetDraftsAsync();
        Task<bool> ExistsByTitleAsync(string title);
        Task<string?> GetTitleByIdAsync(int id);
        Task<int> SaveChangesAsync();

        Task<Movie?> GetByTmdbIdAsync(int tmdbId);

    }
}
