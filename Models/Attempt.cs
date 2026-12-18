namespace Dantal.Models
{
    public class Attempt
    {
        public int Id { get; set; }
        public int StudentId { get; set; }
        public int TestId { get; set; }
        public DateTime StartedAt { get; set; }
        public DateTime DeadlineAt { get; set; }
        public DateTime? FinishedAt { get; set; }
        public int? Score { get; set; }
        public int MaxScore { get; set; }

        public string TestTitle { get; set; } = "";
        public string StudentName { get; set; } = "";
    }
}