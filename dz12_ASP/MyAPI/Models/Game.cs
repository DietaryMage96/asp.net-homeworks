namespace MyAPI.Models
{
    public class Game
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public int Priority { get; set; }
        public bool IsComplited { get; set; }
    }
}
