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
    public class EditTestModel : PageModel
    {
        private TestRepository repository;

        [BindProperty]
        public int Id { get; set; }

        [BindProperty]
        [Required(ErrorMessage = "введите название теста")]
        [StringLength(150)]
        public string Title { get; set; } = "";

        [BindProperty]
        [StringLength(500)]
        public string? Description { get; set; }

        [BindProperty]
        [Range(1, int.MaxValue, ErrorMessage = "укажите правильное время")]
        public int TimeLimit { get; set; }

        public EditTestModel(TestRepository repository)
        {
            this.repository = repository;
        }

        public IActionResult OnGet(int id)
        {
            if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier),
                out int teacherId))
            {
                return Forbid();
            }

            Test? test = repository.GetById(id, teacherId);

            if (test == null || test.IsPublished)
            {
                return NotFound();
            }

            Id = test.Id;
            Title = test.Title;
            Description = test.Description;
            TimeLimit = test.TimeLimit;

            return Page();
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

            test.Id = Id;
            test.TeacherId = teacherId;
            test.Title = Title.Trim();
            test.Description = Description;
            test.TimeLimit = TimeLimit;

            if (!repository.UpdateTest(test))
            {
                return NotFound();
            }

            return RedirectToPage("/Teacher/Index");
        }
    }
}