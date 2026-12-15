namespace Dantal.Models
{
    public class Test
    {
        public int Id { get; set; }
        public int TeacherId { get; set; }
        public string Title { get; set; } = "";
        public string? Description { get; set; }
        public int TimeLimit { get; set; }
        public DateTime CreatedAt { get; set; }
        public bool IsPublished { get; set; }
    }
}