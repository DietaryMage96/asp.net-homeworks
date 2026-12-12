using System.Text.Json.Serialization;

namespace LearningPlatformApi.Models
{
    public class Instructor
    {
        public int Id { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string Specialization { get; set; } = string.Empty;

        [JsonIgnore]
        public List<Course> Courses { get; set; } = new();
    }
}
