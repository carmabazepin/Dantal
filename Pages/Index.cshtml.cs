using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Dantal.Pages
{
    public class IndexModel : PageModel
    {
        public IActionResult OnGet()
        {
            if (User.IsInRole("teacher"))
            {
                return RedirectToPage("/Teacher/Index");
            }

            if (User.IsInRole("student"))
            {
                return RedirectToPage("/Student/Index");
            }

            return RedirectToPage("/Login");
        }
    }
}