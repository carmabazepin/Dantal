using Dantal.Data;
using Dantal.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Security.Claims;

namespace Dantal.Pages.Teacher
{
    [Authorize(Roles = "teacher")]
    public class IndexModel : PageModel
    {
        private TestRepository repository;

        public List<Test> Tests { get; set; } = new List<Test>();

        public IndexModel(TestRepository repository)
        {
            this.repository = repository;
        }

        public IActionResult OnGet()
        {
            if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier),
                out int teacherId))
            {
                return Forbid();
            }

            Tests = repository.GetByTeacher(teacherId);

            return Page();
        }
        public IActionResult OnPostDelete(int id)
        {
            if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier),
                out int teacherId))
            {
                return Forbid();
            }

            if (repository.DeleteTest(id, teacherId))
            {
                TempData["Message"] = "тест успешно удалён";
            }
            else
            {
                TempData["Error"] = "не удалось удалить тест";
            }

            return RedirectToPage("/Teacher/Index");
        }
    }
}