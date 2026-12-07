using MediBook.Areas.Identity.Pages.Account;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using WebApplication2.Models;

namespace MediBook.Areas.Identity.Pages.Account;

[AllowAnonymous]
public class AdminLoginModel(
    SignInManager<ApplicationUser> signInManager,
    UserManager<ApplicationUser> userManager,
    ILogger<AdminLoginModel> logger) : PageModel
{
    [BindProperty]
    public LoginModel.InputModel Input { get; set; } = new();

    public string? ReturnUrl { get; set; }

    public IActionResult OnGet(string? returnUrl = null)
    {
        ReturnUrl = returnUrl;
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(string? returnUrl = null)
    {
        ReturnUrl = returnUrl;
        if (!ModelState.IsValid)
        {
            return Page();
        }

        var result = await signInManager.PasswordSignInAsync(
            Input.Email,
            Input.Password,
            Input.RememberMe,
            lockoutOnFailure: true);

        if (result.Succeeded)
        {
            var user = await userManager.FindByEmailAsync(Input.Email);
            if (user is null)
            {
                logger.LogError("Identity accepted a sign-in but the account {Email} could not be loaded.", Input.Email);
                await signInManager.SignOutAsync();
                ModelState.AddModelError(string.Empty, "Impossible de charger ce compte. Veuillez réessayer.");
                return Page();
            }

            if (!await userManager.IsInRoleAsync(user, "Admin"))
            {
                await signInManager.SignOutAsync();
                ModelState.AddModelError(string.Empty, "Ce compte ne dispose pas des droits administrateur.");
                return Page();
            }

            logger.LogInformation("Administrator {UserId} signed in.", user.Id);
            if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return LocalRedirect(returnUrl);
            }

            return LocalRedirect("/Admin");
        }

        if (result.RequiresTwoFactor)
        {
            return RedirectToPage("./LoginWith2fa", new { ReturnUrl = returnUrl, RememberMe = Input.RememberMe });
        }

        if (result.IsLockedOut)
        {
            logger.LogWarning("Administrator account {Email} is locked out.", Input.Email);
            ModelState.AddModelError(string.Empty, "Ce compte est temporairement verrouillé. Veuillez réessayer plus tard.");
            return Page();
        }

        ModelState.AddModelError(string.Empty, "Adresse courriel ou mot de passe incorrect.");
        return Page();
    }
}
