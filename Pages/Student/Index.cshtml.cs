using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Dantal.Pages.Student
{
    [Authorize(Roles = "student")]
    public class IndexModel : PageModel
    {
        public void OnGet()
        {
        }
    }
}