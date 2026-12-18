using Dantal.Data;
using Dantal.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Security.Claims;

namespace Dantal.Pages.Student
{
    [Authorize(Roles = "student")]
    public class IndexModel : PageModel
    {
        private TestRepository repository;
        private AttemptRepository attemptRepository;

        public List<Test> Tests { get; set; } = new List<Test>();
        public List<Attempt> History { get; set; } = new List<Attempt>();

        public IndexModel(TestRepository repository,
            AttemptRepository attemptRepository)
        {
            this.repository = repository;
            this.attemptRepository = attemptRepository;
        }

        public IActionResult OnGet()
        {
            if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier),
                out int studentId))
            {
                return Forbid();
            }

            Tests = repository.GetPublishedTests();
            History = attemptRepository.GetHistory(studentId);

            return Page();
        }

        public IActionResult OnPostStart(int testId)
        {
            if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier),
                out int studentId))
            {
                return Forbid();
            }

            int? attemptId = attemptRepository.StartAttempt(testId, studentId);

            if (attemptId == null)
            {
                return NotFound();
            }

            return RedirectToPage("/Student/TakeTest",
                new { id = attemptId.Value });
        }
    }
}