using Dantal.Data;
using Dantal.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Security.Claims;

namespace Dantal.Pages.Student
{
    [Authorize(Roles = "student")]
    public class TakeTestModel : PageModel
    {
        private AttemptRepository repository;
        private QuestionRepository questionRepository;

        public Attempt CurrentAttempt { get; set; } = new Attempt();
        public List<Question> Questions { get; set; } = new List<Question>();

        public TakeTestModel(AttemptRepository repository,
            QuestionRepository questionRepository)
        {
            this.repository = repository;
            this.questionRepository = questionRepository;
        }

        public IActionResult OnGet(int id)
        {
            if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier),
                out int studentId))
            {
                return Forbid();
            }

            Attempt? attempt = repository.GetById(id, studentId);

            if (attempt == null)
            {
                return NotFound();
            }

            if (attempt.FinishedAt != null)
            {
                return RedirectToPage("/Student/Result", new { id = id });
            }

            if (DateTime.UtcNow >= attempt.DeadlineAt)
            {
                if (!repository.FinishAttempt(id, studentId,
                    new Dictionary<int, List<int>>(),
                    new Dictionary<int, string>()))
                {
                    return NotFound();
                }

                return RedirectToPage("/Student/Result", new { id = id });
            }

            CurrentAttempt = attempt;

            Questions = questionRepository.GetForStudent(id, studentId);

            return Page();
        }

        public async Task<IActionResult> OnPostAsync(int id)
        {
            if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier),
                out int studentId))
            {
                return Forbid();
            }

            Attempt? attempt = repository.GetById(id, studentId);

            if (attempt == null)
            {
                return NotFound();
            }

            if (attempt.FinishedAt != null)
            {
                return RedirectToPage("/Student/Result", new { id = id });
            }

            Questions = questionRepository.GetForStudent(id, studentId);

            Dictionary<int, List<int>> selectedOptions =
                new Dictionary<int, List<int>>();

            Dictionary<int, string> answerTexts =
                new Dictionary<int, string>();

            var form = await Request.ReadFormAsync();

            foreach (var question in Questions)
            {
                if (question.QuestionType == "open")
                {
                    string text = form[$"AnswerTexts[{question.Id}]"].ToString();

                    if (text.Length > 500)
                    {
                        return BadRequest();
                    }

                    answerTexts[question.Id] = text;
                }
                else
                {
                    List<int> options = new List<int>();

                    foreach (var value in form[$"SelectedOptions[{question.Id}]"])
                    {
                        if (int.TryParse(value, out int optionId))
                        {
                            options.Add(optionId);
                        }
                        else
                        {
                            return BadRequest();
                        }
                    }

                    selectedOptions[question.Id] = options;
                }
            }

            if (!repository.FinishAttempt(id, studentId,
                selectedOptions, answerTexts))
            {
                return NotFound();
            }

            return RedirectToPage("/Student/Result", new { id = id });
        }
    }
}