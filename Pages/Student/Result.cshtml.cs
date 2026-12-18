using Dantal.Data;
using Dantal.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Security.Claims;

namespace Dantal.Pages.Student
{
    [Authorize(Roles = "student")]
    public class ResultModel : PageModel
    {
        private AttemptRepository repository;

        public Attempt CurrentAttempt { get; set; } = new Attempt();
        public double Percentage { get; set; }

        public ResultModel(AttemptRepository repository)
        {
            this.repository = repository;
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

            if (attempt.FinishedAt == null)
            {
                return RedirectToPage("/Student/TakeTest", new { id = id });
            }

            CurrentAttempt = attempt;

            Percentage = Math.Round(
                (double)(attempt.Score ?? 0) / attempt.MaxScore * 100, 1);

            return Page();
        }
    }
}