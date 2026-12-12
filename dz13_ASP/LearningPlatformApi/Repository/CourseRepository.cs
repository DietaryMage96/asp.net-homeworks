using LearningPlatformApi.Context;
using LearningPlatformApi.Models;
using Microsoft.EntityFrameworkCore;

namespace LearningPlatformApi.Repository
{
    public class CourseRepository : ICourseRepository
    {
        private readonly AppDbContext _context;
        public CourseRepository(AppDbContext context)
        {
            _context = context;
        }
        public async Task<List<Course>> GetAllAsync()
        {
            return await _context.Courses
                .Include(c => c.Category)
                .Include(c => c.Instructor)
                .ToListAsync();
        }

        public async Task<Course?> GetByIdAsync(int id)
        {
            return await _context.Courses
                .Include(c => c.Category)
                .Include(c => c.Instructor)
                .FirstOrDefaultAsync(c => c.Id == id);
        }

        public async Task<List<Course>> SearchAsync(string? title, string? category, string? level, double? maxPrice)
        {
            IQueryable<Course> query = _context.Courses;

            if (!string.IsNullOrWhiteSpace(title))
            {
                var normalizedTitle = title.Trim().ToLower();
                query = query.Where(c => c.Title.ToLower().Contains(normalizedTitle));
            }

            if (!string.IsNullOrWhiteSpace(category))
            {
                var normalizedCategory = category.Trim().ToLower();
                query = query.Where(c => c.Category != null && c.Category.Name.ToLower().Contains(normalizedCategory));
            }

            if (!string.IsNullOrWhiteSpace(level))
            {
                var normalizedLevel = level.Trim().ToLower();
                query = query.Where(c => c.Level.ToLower() == normalizedLevel);
            }

            if (maxPrice > 0)
            {
                query = query.Where(c => c.Price <= maxPrice);
            }

            return await query.ToListAsync();
        }

        public async Task<Course> AddAsync(Course course)
        {
            _context.Courses.Add(course);
            await _context.SaveChangesAsync();

            return await GetByIdAsync(course.Id) ?? course;
        }

        public async Task<bool> DeleteAsync(int id)
        {
            var course = await _context.Courses.FindAsync(id);
            if (course is null)
                return false;

            _context.Courses.Remove(course);
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> CategoryExistsAsync(int categoryId)
        {
            return await _context.Categories.AnyAsync(c => c.Id == categoryId);
        }

        public async Task<bool> InstructorExistsAsync(int instructorId)
        {
            return await _context.Instructors.AnyAsync(i => i.Id == instructorId);
        }
    }
}
