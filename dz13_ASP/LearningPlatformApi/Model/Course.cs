namespace LearningPlatformApi.Models
{
    public class Course
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Level { get; set; } = "Beginner";
        public int DurationHours { get; set; }
        public double Price { get; set; }

        public int CategoryId { get; set; }
        public Category? Category { get; set; }

        public int InstructorId { get; set; }
        public Instructor? Instructor { get; set; }
    }
}
