using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Dantal.Pages.Teacher
{
    [Authorize(Roles = "teacher")]
    public class IndexModel : PageModel
    {
        public void OnGet()
        {
        }
    }
}