using Dantal.Data;
using Dantal.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Security.Claims;
using System.ComponentModel.DataAnnotations;

namespace Dantal.Pages
{
    public class LoginModel : PageModel
    {
        private UserRepository repository;
        private IPasswordHasher<User> hasher;

        [BindProperty]
        [Required(ErrorMessage = "введите логин")]
        [StringLength(50)]
        public string Login { get; set; } = "";

        [BindProperty]
        [Required(ErrorMessage = "введите пароль")]
        public string Password { get; set; } = "";

        public LoginModel(UserRepository repository,
            IPasswordHasher<User> hasher)
        {
            this.repository = repository;
            this.hasher = hasher;
        }

        public async Task<IActionResult> OnPostAsync()
        {
            if (!ModelState.IsValid)
            {
                return Page();
            }

            User? user = repository.GetByLogin(Login);

            if (user == null ||
                hasher.VerifyHashedPassword(user, user.PasswordHash, Password)
                == PasswordVerificationResult.Failed)
            {
                ModelState.AddModelError("", "неверный логин или пароль");
                return Page();
            }

            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Name, user.FullName),
                new Claim(ClaimTypes.Role, user.Role)
            };

            var identity = new ClaimsIdentity(claims,
                CookieAuthenticationDefaults.AuthenticationScheme);

            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                new ClaimsPrincipal(identity));

            if (user.Role == "teacher")
            {
                return RedirectToPage("/Teacher/Index");
            }
            else
            {
                return RedirectToPage("/Student/Index");
            }
        }
    }
}