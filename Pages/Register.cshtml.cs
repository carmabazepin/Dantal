using Dantal.Data;
using Dantal.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.ComponentModel.DataAnnotations;

namespace Dantal.Pages
{
    public class RegisterModel : PageModel
    {
        private UserRepository repository;
        private IPasswordHasher<User> hasher;

        [BindProperty]
        [Required(ErrorMessage = "введите фио")]
        [StringLength(100)]
        public string FullName { get; set; } = "";

        [BindProperty]
        [Required(ErrorMessage = "введите логин")]
        [StringLength(50, MinimumLength = 3,
            ErrorMessage = "логин должен содержать от 3 до 50 символов")]
        public string Login { get; set; } = "";

        [BindProperty]
        [Required(ErrorMessage = "введите пароль")]
        [StringLength(128, MinimumLength = 8,
            ErrorMessage = "пароль должен содержать от 8 до 128 символов")]
        public string Password { get; set; } = "";

        [BindProperty]
        [Required(ErrorMessage = "повторите пароль")]
        [Compare(nameof(Password), ErrorMessage = "пароли не совпадают")]
        public string ConfirmPassword { get; set; } = "";

        public RegisterModel(UserRepository repository,
            IPasswordHasher<User> hasher)
        {
            this.repository = repository;
            this.hasher = hasher;
        }

        public IActionResult OnGet()
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                return RedirectToPage("/Index");
            }

            return Page();
        }

        public IActionResult OnPost()
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                return RedirectToPage("/Index");
            }

            if (!ModelState.IsValid)
            {
                return Page();
            }

            User user = new User();

            user.FullName = FullName.Trim();
            user.Login = Login.Trim();
            user.Role = "student";

            if (user.Login.Length < 3)
            {
                ModelState.AddModelError("", "логин слишком короткий");
                return Page();
            }

            user.PasswordHash = hasher.HashPassword(user, Password);

            if (!repository.RegisterStudent(user))
            {
                ModelState.AddModelError("", "такой логин уже существует");
                return Page();
            }

            TempData["Message"] = "регистрация прошла успешно";

            return RedirectToPage("/Login");
        }
    }
}