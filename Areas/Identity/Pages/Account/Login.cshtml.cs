using System.ComponentModel.DataAnnotations;
using MediBook.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using WebApplication2.Models;

namespace MediBook.Areas.Identity.Pages.Account;

[AllowAnonymous]
public class LoginModel(
    SignInManager<ApplicationUser> signInManager,
    UserManager<ApplicationUser> userManager,
    ILogger<LoginModel> logger) : PageModel
{
    [BindProperty]
    public InputModel Input { get; set; } = new();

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

            var roles = await userManager.GetRolesAsync(user);
            if (!roles.Contains("Admin")
                && !roles.Contains("Patient")
                && !roles.Contains("Medecin"))
            {
                var assignPatientResult = await userManager.AddToRoleAsync(user, "Patient");
                if (!assignPatientResult.Succeeded)
                {
                    logger.LogError(
                        "Could not assign the Patient role to existing account {UserId}: {Errors}",
                        user.Id,
                        string.Join("; ", assignPatientResult.Errors.Select(error => error.Description)));
                    await signInManager.SignOutAsync();
                    ModelState.AddModelError(string.Empty, "Aucun profil n'a pu être attribué à ce compte. Contactez l'administrateur.");
                    return Page();
                }

                await signInManager.RefreshSignInAsync(user);
                roles = await userManager.GetRolesAsync(user);
            }

            if (!roles.Contains("Patient") && !roles.Contains("Medecin"))
            {
                await signInManager.SignOutAsync();
                ModelState.AddModelError(string.Empty, "Ce compte ne dispose pas d'un accès patient ou médecin. Utilisez la page de connexion correspondant à votre rôle.");
                return Page();
            }

            logger.LogInformation("User {UserId} signed in.", user.Id);
            if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return LocalRedirect(returnUrl);
            }

            return LocalRedirect(roles.Contains("Medecin") ? "/EspaceMedecin" : "/RendezVous");
        }

        if (result.RequiresTwoFactor)
        {
            return RedirectToPage("./LoginWith2fa", new { ReturnUrl = returnUrl, RememberMe = Input.RememberMe });
        }

        if (result.IsLockedOut)
        {
            logger.LogWarning("Account {Email} is locked out.", Input.Email);
            ModelState.AddModelError(string.Empty, "Ce compte est temporairement verrouillé. Veuillez réessayer plus tard.");
            return Page();
        }

        ModelState.AddModelError(string.Empty, "Adresse courriel ou mot de passe incorrect.");
        return Page();
    }

    public class InputModel
    {
        [Required(ErrorMessage = "L'adresse courriel est obligatoire.")]
        [EmailAddress(ErrorMessage = "L'adresse courriel n'est pas valide.")]
        [Display(Name = "Adresse courriel")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Le mot de passe est obligatoire.")]
        [DataType(DataType.Password)]
        [Display(Name = "Mot de passe")]
        public string Password { get; set; } = string.Empty;

        [Display(Name = "Se souvenir de moi")]
        public bool RememberMe { get; set; }
    }
}
