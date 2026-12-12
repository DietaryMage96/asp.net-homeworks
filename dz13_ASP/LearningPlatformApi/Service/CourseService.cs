using LearningPlatformApi.Models;
using LearningPlatformApi.Repository;

namespace LearningPlatformApi.Service
{
    public class CourseService
    {
        private readonly ICourseRepository _repository;
        private static readonly string[] AllowedLevels = ["Beginner", "Intermediate", "Advanced"];

        public CourseService(ICourseRepository repository)
        {
            _repository = repository;
        }

        public Task<List<Course>> GetAllCoursesAsync()
        {
            return _repository.GetAllAsync();
        }

        public Task<Course?> GetCourseByIdAsync(int id)
        {
            return _repository.GetByIdAsync(id);
        }

        public Task<List<Course>> SearchCoursesAsync(string? title, string? category, string? level, double? maxPrice)
        {
            return _repository.SearchAsync(title, category, level, maxPrice);
        }

        public async Task<Course> CreateCourseAsync(Course course)
        {
            if (string.IsNullOrWhiteSpace(course.Title) || course.Title.Trim().Length < 3)
                throw new ArgumentException("Course title must contain at least 3 characters.");

            if (course.Price < 0)
                throw new ArgumentException("Course price cannot be negative.");

            if (course.DurationHours <= 0 || course.DurationHours > 500)
                throw new ArgumentException("Course duration must be between 1 and 500 hours.");

            var matchedLevel = AllowedLevels.FirstOrDefault(l => l.ToLower().Equals(course.Level?.Trim().ToLower()));

            if (matchedLevel is null)
                throw new ArgumentException("Course level must be one of: Beginner, Intermediate, Advanced.");

            if (!await _repository.CategoryExistsAsync(course.CategoryId))
                throw new ArgumentException($"Category with Id = {course.CategoryId} not found.");

            if (!await _repository.InstructorExistsAsync(course.InstructorId))
                throw new ArgumentException($"Instructor with Id = {course.InstructorId} not found.");

            course.Title = course.Title.Trim();
            course.Description = course.Description.Trim();
            course.Level = matchedLevel;

            return await _repository.AddAsync(course);
        }

        public Task<bool> DeleteCourseAsync(int id)
        {
            return _repository.DeleteAsync(id);
        }
    }
}
