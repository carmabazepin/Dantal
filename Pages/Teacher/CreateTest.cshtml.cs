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
    public class CreateTestModel : PageModel
    {
        private TestRepository repository;

        [BindProperty]
        [Required(ErrorMessage = "введите название теста")]
        [StringLength(150, ErrorMessage = "название слишком длинное")]
        public string Title { get; set; } = "";

        [BindProperty]
        [StringLength(500, ErrorMessage = "описание слишком длинное")]
        public string? Description { get; set; }

        [BindProperty]
        [Range(1, int.MaxValue, ErrorMessage = "укажите правильное время")]
        public int TimeLimit { get; set; } = 20;

        public CreateTestModel(TestRepository repository)
        {
            this.repository = repository;
        }

        public IActionResult OnPost()
        {
            if (!ModelState.IsValid)
            {
                return Page();
            }

            if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier),
                out int teacherId))
            {
                return Forbid();
            }

            Test test = new Test();

            test.TeacherId = teacherId;
            test.Title = Title.Trim();
            test.Description = Description;
            test.TimeLimit = TimeLimit;

            repository.AddTest(test);

            return RedirectToPage("/Teacher/Index");
        }
    }
}