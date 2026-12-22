using Dll.Context;
using Dll.Filters;
using Domain.Models;
using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.EntityFrameworkCore;

namespace Dll.Repository
{
    public class MovieSessionRepository : IMovieSessionRepository
    {
        private readonly AppDbContext _context;

        public MovieSessionRepository(AppDbContext context)
        {
            _context = context;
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
            return await _context.MovieSessions
                .Include(s => s.Movie)
                .FirstOrDefaultAsync(s => s.Id == id);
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
