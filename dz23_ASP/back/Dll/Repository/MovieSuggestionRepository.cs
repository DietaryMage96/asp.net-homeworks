using Dll.Context;
using Domain.Models;
using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.EntityFrameworkCore;

namespace Dll.Repository
{
    public class MovieSuggestionRepository : IMovieSuggestionRepository
    {
        private readonly AppDbContext _context;

        public MovieSuggestionRepository(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IEnumerable<MovieSuggestion>> GetAllAsync()
        {
            return await _context.MovieSuggestions
                .Include(s => s.User)
                .Include(s => s.ReviewedByUser)
                .OrderByDescending(s => s.CreatedAtUtc)
                .ToListAsync();
        }

        public async Task<List<MovieSuggestion>> GetByUserIdAsync(string userId)
        {
            return await _context.MovieSuggestions
                .Include(s => s.User)
                .Include(s => s.ReviewedByUser)
                .Where(s => s.UserId == userId)
                .OrderByDescending(s => s.CreatedAtUtc)
                .ToListAsync();
        }

        public async Task<MovieSuggestion?> GetByIdAsync(int id)
        {
            return await _context.MovieSuggestions
                .Include(s => s.User)
                .Include(s => s.ReviewedByUser)
                .FirstOrDefaultAsync(s => s.Id == id);
        }

        public async Task Add(MovieSuggestion data)
        {
            await _context.MovieSuggestions.AddAsync(data);
        }

        public Task Update(MovieSuggestion data)
        {
            _context.MovieSuggestions.Update(data);
            return Task.CompletedTask;
        }

        public Task Delete(MovieSuggestion data)
        {
            _context.MovieSuggestions.Remove(data);
            return Task.CompletedTask;
        }

        public async Task<int> SaveChangesAsync()
        {
            return await _context.SaveChangesAsync();
        }
    }
}
