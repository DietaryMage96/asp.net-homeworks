using Dll.Context;
using Dll.Filters;
using Domain.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;

namespace Dll.Repository
{
    public class MovieSessionRepository : IMovieSessionRepository
    {
        private readonly AppDbContext _context;

        private readonly ILogger<MovieSessionRepository> _logger;

        public MovieSessionRepository(
            AppDbContext context,
            ILogger<MovieSessionRepository> logger)
        {
            _context = context;
            _logger = logger;
        }

        public async Task<IEnumerable<MovieSession>> GetAllAsync()
        {
            var now = DateTime.Now;
            return await _context.MovieSessions
                .Include(s => s.Movie)
                .Where(s => s.StartsAt > now)
                .OrderBy(s => s.StartsAt)
                .ToListAsync();
        }

        public async Task<MovieSession?> GetByIdAsync(int id)
        {
            var stopwatch = Stopwatch.StartNew();

            var session = await _context.MovieSessions
                .Include(s => s.Movie)
                .FirstOrDefaultAsync(s => s.Id == id);

            stopwatch.Stop();

            if (session != null)
            {
                _logger.LogDebug(
                    "Operation {Operation} for SessionId {SessionId}: {Result} in {ElapsedMs:F2} ms",
                    nameof(GetByIdAsync),
                    id,
                    "Found",
                    stopwatch.Elapsed.TotalMilliseconds);
            }
            else
            {
                _logger.LogInformation(
                    "Operation {Operation} for SessionId {SessionId}: {Result} in {ElapsedMs:F2} ms",
                    nameof(GetByIdAsync),
                    id,
                    "NotFound",
                    stopwatch.Elapsed.TotalMilliseconds);
            }

            return session;
        }

        public async Task<List<MovieSession>> GetByFilterAsync(MovieSessionFilter filter)
        {
            var query = _context.MovieSessions
                .Include(s => s.Movie)
                .AsQueryable();

            if (!filter.IncludePast)
            {
                var now = DateTime.Now;
                query = query.Where(s => s.StartsAt > now);
            }

            if (filter.MovieId.HasValue)
            {
                query = query.Where(s => s.MovieId == filter.MovieId.Value);
            }

            if (filter.MaxPrice.HasValue)
            {
                query = query.Where(s => s.Price <= filter.MaxPrice.Value);
            }

            if (filter.Date.HasValue)
            {
                var startOfDay = filter.Date.Value.Date;
                var endOfDay = startOfDay.AddDays(1);
                query = query.Where(s => s.StartsAt >= startOfDay && s.StartsAt < endOfDay);
            }

            return await query
                .OrderBy(s => s.StartsAt)
                .ToListAsync();
        }

        public async Task<List<MovieSession>> GetUpcomingByMovieIdAsync(int movieId, DateTime now)
        {
            return await _context.MovieSessions
                .Include(s => s.Movie)
                .Where(s => s.MovieId == movieId && s.StartsAt > now)
                .OrderBy(s => s.StartsAt)
                .ToListAsync();
        }

        public async Task<bool> HasFutureSessionsAsync(int movieId, DateTime now)
        {
            return await _context.MovieSessions
                .AnyAsync(s => s.MovieId == movieId && s.StartsAt > now);
        }

        public async Task<bool> HasAnySessionsAsync(int movieId)
        {
            return await _context.MovieSessions
                .AnyAsync(s => s.MovieId == movieId);
        }

        public async Task Add(MovieSession data)
        {
            await _context.MovieSessions.AddAsync(data);
        }

        public Task Update(MovieSession data)
        {
            _context.MovieSessions.Update(data);
            return Task.CompletedTask;
        }

        public Task Delete(MovieSession data)
        {
            _context.MovieSessions.Remove(data);
            return Task.CompletedTask;
        }

        public async Task<int> SaveChangesAsync()
        {
            return await _context.SaveChangesAsync();
        }
    }
}
