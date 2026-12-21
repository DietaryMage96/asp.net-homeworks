using Dll.Context;
using Dll.Filters;
using Domain.Models;
using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;

namespace Dll.Repository
{
    public class MovieRepository : IMovieRepository
    {
        private readonly AppDbContext _context;

        public MovieRepository(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IEnumerable<Movie>> GetAllAsync()
        {
            return await _context.Movies
                .Where(m => m.IsPublished)
                .Include(m => m.Comments)
                .ToListAsync();
        }

        public async Task<Movie?> GetByIdAsync(int id)
        {
            return await _context.Movies
                .Include(m => m.Comments)
                .FirstOrDefaultAsync(m => m.Id == id);
        }

        public async Task Add(Movie data)
        {
            await _context.Movies.AddAsync(data);
            await _context.SaveChangesAsync();
        }

        public async Task Update(Movie data)
        {
            _context.Movies.Update(data);
            await _context.SaveChangesAsync();
        }

        public async Task Delete(Movie data)
        {
            _context.Movies.Remove(data);
            await _context.SaveChangesAsync();
        }

        public async Task<(List<Movie> Items, int TotalCount)> SearchByFilterAsync(
            Expression<Func<Movie, bool>> predicate,
            int page,
            int pageSize)
        {
            var query = _context.Movies
                .Where(m => m.IsPublished)
                .Where(predicate);

            var totalCount = await query.CountAsync();

            var items = await query
                .OrderBy(m => m.Id)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return (items, totalCount);
        }

        public async Task<List<Movie>> GetDraftsAsync()
        {
            return await _context.Set<Movie>()
                .Include(m => m.Comments)
                .Where(m => !m.IsPublished)
                .ToListAsync();
        }

    }    
}
