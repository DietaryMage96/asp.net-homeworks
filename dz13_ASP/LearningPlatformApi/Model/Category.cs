using System.Text.Json.Serialization;

namespace LearningPlatformApi.Models
{
    public class Category
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;

        [JsonIgnore]
        public List<Course> Courses { get; set; } = new();
    }
}
