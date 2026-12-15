using Dantal.Data;
using Dantal.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Security.Claims;

namespace Dantal.Pages.Teacher
{
    [Authorize(Roles = "teacher")]
    public class QuestionsModel : PageModel
    {
        private TestRepository testRepository;
        private QuestionRepository questionRepository;

        public Test CurrentTest { get; set; } = new Test();
        public List<Question> Questions { get; set; } = new List<Question>();

        public QuestionsModel(TestRepository testRepository,
            QuestionRepository questionRepository)
        {
            this.testRepository = testRepository;
            this.questionRepository = questionRepository;
        }

        public IActionResult OnGet(int id)
        {
            if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier),
                out int teacherId))
            {
                return Forbid();
            }

            Test? test = testRepository.GetById(id, teacherId);

            if (test == null)
            {
                return NotFound();
            }

            CurrentTest = test;
            Questions = questionRepository.GetByTest(id, teacherId);

            return Page();
        }
        public IActionResult OnPostDelete(int id, int questionId)
        {
            if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier),
                out int teacherId))
            {
                return Forbid();
            }

            if (questionRepository.DeleteQuestion(questionId, id, teacherId))
            {
                TempData["Message"] = "вопрос успешно удалён";
            }
            else
            {
                TempData["Error"] = "не удалось удалить вопрос";
            }

            return RedirectToPage("/Teacher/Questions", new { id = id });
        }
        public IActionResult OnPostPublish(int id)
        {
            if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier),
                out int teacherId))
            {
                return Forbid();
            }

            if (testRepository.PublishTest(id, teacherId))
            {
                TempData["Message"] = "тест успешно опубликован";
            }
            else
            {
                TempData["Error"] = "не удалось опубликовать тест";
            }

            return RedirectToPage("/Teacher/Questions", new { id = id });
        }
    }
}