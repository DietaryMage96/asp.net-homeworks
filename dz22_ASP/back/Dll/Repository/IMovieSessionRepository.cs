using Dll.Filters;
using Domain.Models;
using System;
using System.Collections.Generic;
using System.Text;

namespace Dll.Repository
{
    public interface IMovieSessionRepository : IRepository<MovieSession, int>
    {
        Task<List<MovieSession>> GetByFilterAsync(MovieSessionFilter filter);
        Task<List<MovieSession>> GetUpcomingByMovieIdAsync(int movieId, DateTime now);
        Task<bool> HasFutureSessionsAsync(int movieId, DateTime now);
        Task<bool> HasAnySessionsAsync(int movieId);
        Task<int> SaveChangesAsync();
    }
}
