using Dantal.Data;
using Dantal.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;

namespace Dantal.Pages.Teacher
{
    [Authorize(Roles = "teacher")]
    public class AddQuestionModel : PageModel
    {
        private TestRepository testRepository;
        private QuestionRepository questionRepository;

        [BindProperty]
        public int TestId { get; set; }

        [BindProperty]
        public int? QuestionId { get; set; }

        [BindProperty]
        [Required(ErrorMessage = "введите текст вопроса")]
        [StringLength(1000)]
        public string QuestionText { get; set; } = "";

        [BindProperty]
        public string QuestionType { get; set; } = "single";

        [BindProperty]
        [Range(1, 100, ErrorMessage = "укажите от 1 до 100 баллов")]
        public int Points { get; set; } = 1;

        [BindProperty]
        [StringLength(500)]
        public string? CorrectAnswer { get; set; }

        [BindProperty]
        public List<QuestionOption> Options { get; set; } =
            new List<QuestionOption>
            {
                new QuestionOption(),
                new QuestionOption(),
                new QuestionOption(),
                new QuestionOption()
            };

        public AddQuestionModel(TestRepository testRepository,
            QuestionRepository questionRepository)
        {
            this.testRepository = testRepository;
            this.questionRepository = questionRepository;
        }

        public IActionResult OnGet(int id, int? questionId)
        {
            if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier),
                out int teacherId))
            {
                return Forbid();
            }

            Test? test = testRepository.GetById(id, teacherId);

            if (test == null || test.IsPublished)
            {
                return NotFound();
            }

            TestId = id;
            QuestionId = questionId;

            if (questionId.HasValue)
            {
                Question? question = questionRepository
                    .GetByTest(id, teacherId)
                    .Find(q => q.Id == questionId.Value);

                if (question == null)
                {
                    return NotFound();
                }

                QuestionText = question.QuestionText;
                QuestionType = question.QuestionType;
                Points = question.Points;
                CorrectAnswer = question.CorrectAnswer;

                Options = questionRepository.GetOptions(
                    question.Id, id, teacherId);

                if (Options.Count > 4)
                {
                    return BadRequest();
                }

                while (Options.Count < 4)
                {
                    Options.Add(new QuestionOption());
                }
            }

            return Page();
        }

        public IActionResult OnPost()
        {
            if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier),
                out int teacherId))
            {
                return Forbid();
            }

            Test? test = testRepository.GetById(TestId, teacherId);

            if (test == null || test.IsPublished)
            {
                return NotFound();
            }

            List<QuestionOption> selectedOptions = new List<QuestionOption>();

            switch (QuestionType)
            {
                case "single":
                case "multiple":

                    if (Options.Count != 4)
                    {
                        return BadRequest();
                    }

                    foreach (var option in Options)
                    {
                        if (!string.IsNullOrWhiteSpace(option.OptionText))
                        {
                            option.OptionText = option.OptionText.Trim();

                            if (option.OptionText.Length > 500)
                            {
                                ModelState.AddModelError("", "вариант ответа слишком длинный");
                            }

                            selectedOptions.Add(option);
                        }
                        else if (option.IsCorrect)
                        {
                            ModelState.AddModelError("", "заполните отмеченный вариант ответа");
                        }
                    }

                    if (selectedOptions.Count < 2)
                    {
                        ModelState.AddModelError("", "добавьте минимум два варианта ответа");
                    }

                    int correctCount = selectedOptions.Count(o => o.IsCorrect);

                    if (QuestionType == "single" && correctCount != 1)
                    {
                        ModelState.AddModelError("", "выберите один правильный ответ");
                    }

                    if (QuestionType == "multiple" && correctCount < 2)
                    {
                        ModelState.AddModelError("", "выберите минимум два правильных ответа");
                    }

                    break;

                case "open":

                    if (string.IsNullOrWhiteSpace(CorrectAnswer))
                    {
                        ModelState.AddModelError("", "введите правильный ответ");
                    }

                    break;

                default:
                    ModelState.AddModelError("", "неверный тип вопроса");
                    break;
            }

            if (!ModelState.IsValid)
            {
                return Page();
            }

            Question question = new Question();
            question.Id = QuestionId ?? 0;
            question.TestId = TestId;
            question.QuestionText = QuestionText.Trim();
            question.QuestionType = QuestionType;
            question.Points = Points;
            question.CorrectAnswer = QuestionType == "open"
                ? CorrectAnswer?.Trim() : null;

            bool result;

            if (QuestionId.HasValue)
            {
                result = questionRepository.UpdateQuestion(
                    question, teacherId, selectedOptions);
            }
            else
            {
                result = questionRepository.AddQuestion(
                    question, teacherId, selectedOptions);
            }

            if (!result)
            {
                return NotFound();
            }

            TempData["Message"] = QuestionId.HasValue
                ? "вопрос успешно изменён"
                : "вопрос успешно добавлен";

            return RedirectToPage("/Teacher/Questions", new { id = TestId });
        }
    }
}