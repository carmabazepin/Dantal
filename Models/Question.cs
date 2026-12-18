namespace Dantal.Models
{
    public class Question
    {
        public int Id { get; set; }
        public int TestId { get; set; }
        public string QuestionText { get; set; } = "";
        public string QuestionType { get; set; } = "";
        public int Points { get; set; }
        public string? CorrectAnswer { get; set; }
        public List<QuestionOption> Options { get; set; } = new List<QuestionOption>();
    }
}