using Dantal.Data;
using Dantal.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.Security.Claims;
using ClosedXML.Excel;
using System.IO;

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
        public IActionResult OnGetExport(int id, int? studentId)
        {
            IActionResult result = OnGet(id, studentId);

            if (result is not PageResult)
            {
                return result;
            }

            using (var workbook = new XLWorkbook())
            {
                var sheet = workbook.Worksheets.Add("результаты");

                sheet.Cell(1, 1).Value = "тест";
                sheet.Cell(1, 2).Value = CurrentTest.Title;

                sheet.Cell(2, 1).Value = "всего попыток";
                sheet.Cell(2, 2).Value = Attempts.Count;

                sheet.Cell(3, 1).Value = "студентов";
                sheet.Cell(3, 2).Value = StudentCount;

                sheet.Cell(4, 1).Value = "средний результат";
                sheet.Cell(4, 2).Value = Average / 100;

                sheet.Cell(5, 1).Value = "лучший результат";
                sheet.Cell(5, 2).Value = BestResult / 100;

                sheet.Range("B4:B5").Style.NumberFormat.Format = "0.0%";

                sheet.Cell(7, 1).Value = "студент";
                sheet.Cell(7, 2).Value = "дата прохождения";
                sheet.Cell(7, 3).Value = "получено баллов";
                sheet.Cell(7, 4).Value = "максимум баллов";
                sheet.Cell(7, 5).Value = "результат";

                int row = 8;

                foreach (var attempt in Attempts)
                {
                    sheet.Cell(row, 1).Value = attempt.StudentName;

                    sheet.Cell(row, 2).Value = DateTime.SpecifyKind(
                        attempt.FinishedAt.GetValueOrDefault(),
                        DateTimeKind.Utc).ToLocalTime();

                    sheet.Cell(row, 2).Style.NumberFormat.Format =
                        "dd.MM.yyyy HH:mm";

                    sheet.Cell(row, 3).Value = attempt.Score ?? 0;
                    sheet.Cell(row, 4).Value = attempt.MaxScore;

                    sheet.Cell(row, 5).Value =
                        GetPercentage(attempt) / 100;

                    sheet.Cell(row, 5).Style.NumberFormat.Format = "0.0%";

                    row++;
                }

                sheet.Range("A1:A5").Style.Font.Bold = true;

                var header = sheet.Range("A7:E7");

                header.Style.Font.Bold = true;
                header.Style.Fill.BackgroundColor = XLColor.LightGray;

                sheet.Columns().AdjustToContents();

                using (var stream = new MemoryStream())
                {
                    workbook.SaveAs(stream);

                    return File(
                        stream.ToArray(),
                        "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                        $"Dantal_{id}_results.xlsx");
                }
            }
        }
    }
}