using Dantal.Data;
using Dantal.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.Security.Claims;

namespace Dantal.Pages.Teacher
{
    [Authorize(Roles = "teacher")]
    public class ResultsModel : PageModel
    {
        private TestRepository testRepository;
        private AttemptRepository attemptRepository;

        public Test CurrentTest { get; set; } = new Test();
        public List<Attempt> Attempts { get; set; } = new List<Attempt>();
        public List<SelectListItem> Students { get; set; } = new List<SelectListItem>();

        public int? StudentId { get; set; }

        public int StudentCount { get; set; }
        public double Average { get; set; }
        public double BestResult { get; set; }

        public int[] Distribution { get; set; } = new int[5];

        public ResultsModel(TestRepository testRepository,
            AttemptRepository attemptRepository)
        {
            this.testRepository = testRepository;
            this.attemptRepository = attemptRepository;
        }

        public IActionResult OnGet(int id, int? studentId)
        {
            if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier),
                out int teacherId))
            {
                return Forbid();
            }

            Test? test = testRepository.GetById(id, teacherId);

            if (test == null || !test.IsPublished)
            {
                return NotFound();
            }

            CurrentTest = test;
            StudentId = studentId;

            List<Attempt> allAttempts =
                attemptRepository.GetTeacherResults(id, teacherId);

            HashSet<int> studentIds = new HashSet<int>();

            foreach (var attempt in allAttempts)
            {
                if (studentIds.Add(attempt.StudentId))
                {
                    Students.Add(new SelectListItem(
                        attempt.StudentName,
                        attempt.StudentId.ToString()));
                }

                if (studentId == null || attempt.StudentId == studentId)
                {
                    Attempts.Add(attempt);
                }
            }

            CalculateStatistics();

            return Page();
        }

        private void CalculateStatistics()
        {
            double sum = 0;
            HashSet<int> students = new HashSet<int>();

            foreach (var attempt in Attempts)
            {
                double percentage = GetPercentage(attempt);

                sum += percentage;
                students.Add(attempt.StudentId);

                if (percentage > BestResult)
                {
                    BestResult = percentage;
                }

                if (percentage < 20)
                    Distribution[0]++;
                else if (percentage < 40)
                    Distribution[1]++;
                else if (percentage < 60)
                    Distribution[2]++;
                else if (percentage < 80)
                    Distribution[3]++;
                else
                    Distribution[4]++;
            }

            StudentCount = students.Count;

            if (Attempts.Count > 0)
            {
                Average = Math.Round(sum / Attempts.Count, 1);
            }

            BestResult = Math.Round(BestResult, 1);
        }

        public double GetPercentage(Attempt attempt)
        {
            return (double)(attempt.Score ?? 0)
                / attempt.MaxScore * 100;
        }
    }
}