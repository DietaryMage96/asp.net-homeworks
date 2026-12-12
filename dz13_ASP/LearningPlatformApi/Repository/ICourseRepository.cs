using LearningPlatformApi.Models;

namespace LearningPlatformApi.Repository
{
    public interface ICourseRepository
    {
        Task<List<Course>> GetAllAsync();
        Task<Course?> GetByIdAsync(int id);
        Task<List<Course>> SearchAsync(string? title, string? category, string? level, double? maxPrice);
        Task<Course> AddAsync(Course course);
        Task<bool> DeleteAsync(int id);
        Task<bool> CategoryExistsAsync(int categoryId);
        Task<bool> InstructorExistsAsync(int instructorId);
    }
}
