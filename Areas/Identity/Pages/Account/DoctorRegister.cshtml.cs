using System.ComponentModel.DataAnnotations;
using MediBook.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using WebApplication2.Models;

namespace MediBook.Areas.Identity.Pages.Account;

[AllowAnonymous]
public class DoctorRegisterModel(
    AppDbContext context,
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager,
    ILogger<DoctorRegisterModel> logger) : PageModel
{
    [BindProperty]
    public InputModel Input { get; set; } = new();

    public List<SelectListItem> Specialites { get; private set; } = new();

    public async Task<IActionResult> OnGetAsync()
    {
        await PopulateSpecialitesAsync();
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!await context.Specialites.AnyAsync(specialite => specialite.Id == Input.SpecialiteId))
        {
            ModelState.AddModelError(
                $"{nameof(Input)}.{nameof(Input.SpecialiteId)}",
                "Veuillez choisir une spécialité valide.");
        }

        if (!ModelState.IsValid)
        {
            await PopulateSpecialitesAsync();
            return Page();
        }

        var user = new ApplicationUser
        {
            UserName = Input.Email,
            Email = Input.Email,
            Nom = Input.Nom.Trim(),
            Prenom = Input.Prenom.Trim(),
            Telephone = string.IsNullOrWhiteSpace(Input.Telephone) ? null : Input.Telephone.Trim()
        };

        await using var transaction = await context.Database.BeginTransactionAsync();
        var createResult = await userManager.CreateAsync(user, Input.Password);
        if (!createResult.Succeeded)
        {
            AddIdentityErrors(createResult);
            await transaction.RollbackAsync();
            await PopulateSpecialitesAsync();
            return Page();
        }

        var roleResult = await userManager.AddToRoleAsync(user, "Medecin");
        if (!roleResult.Succeeded)
        {
            logger.LogError(
                "Could not assign the Medecin role to new account {UserId}: {Errors}",
                user.Id,
                string.Join("; ", roleResult.Errors.Select(error => error.Description)));
            await transaction.RollbackAsync();
            ModelState.AddModelError(string.Empty, "Le compte médecin n'a pas pu être créé. Veuillez réessayer.");
            await PopulateSpecialitesAsync();
            return Page();
        }

        context.Medecins.Add(new Medecin
        {
            UserId = user.Id,
            Nom = user.Nom,
            Prenom = user.Prenom,
            Telephone = user.Telephone,
            Cabinet = string.IsNullOrWhiteSpace(Input.Cabinet) ? null : Input.Cabinet.Trim(),
            SpecialiteId = Input.SpecialiteId
        });
        await context.SaveChangesAsync();
        await transaction.CommitAsync();

        logger.LogInformation("A new doctor account was created.");
        await signInManager.SignInAsync(user, isPersistent: false);
        return LocalRedirect("/EspaceMedecin");
    }

    private async Task PopulateSpecialitesAsync()
    {
        Specialites = await context.Specialites
            .OrderBy(specialite => specialite.Libelle)
            .Select(specialite => new SelectListItem
            {
                Value = specialite.Id.ToString(),
                Text = specialite.Libelle
            })
            .ToListAsync();
    }

    private void AddIdentityErrors(IdentityResult result)
    {
        foreach (var error in result.Errors)
        {
            var message = error.Code switch
            {
                "DuplicateUserName" or "DuplicateEmail" => "Cette adresse courriel est déjà utilisée.",
                "PasswordTooShort" => "Le mot de passe doit contenir au moins 6 caractères.",
                "PasswordRequiresDigit" => "Le mot de passe doit contenir au moins un chiffre.",
                _ => error.Description
            };
            ModelState.AddModelError(string.Empty, message);
        }
    }

    public class InputModel
    {
        [Required(ErrorMessage = "Le prénom est obligatoire.")]
        [StringLength(100)]
        [Display(Name = "Prénom")]
        public string Prenom { get; set; } = string.Empty;

        [Required(ErrorMessage = "Le nom est obligatoire.")]
        [StringLength(100)]
        [Display(Name = "Nom")]
        public string Nom { get; set; } = string.Empty;

        [Phone(ErrorMessage = "Le numéro de téléphone n'est pas valide.")]
        [Display(Name = "Téléphone")]
        public string? Telephone { get; set; }

        [StringLength(200)]
        [Display(Name = "Cabinet")]
        public string? Cabinet { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Veuillez sélectionner une spécialité.")]
        [Display(Name = "Spécialité")]
        public int SpecialiteId { get; set; }

        [Required(ErrorMessage = "L'adresse courriel est obligatoire.")]
        [EmailAddress(ErrorMessage = "L'adresse courriel n'est pas valide.")]
        [Display(Name = "Adresse courriel")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Le mot de passe est obligatoire.")]
        [DataType(DataType.Password)]
        [StringLength(100, MinimumLength = 6, ErrorMessage = "Le mot de passe doit contenir entre 6 et 100 caractères.")]
        [Display(Name = "Mot de passe")]
        public string Password { get; set; } = string.Empty;

        [Required(ErrorMessage = "Veuillez confirmer le mot de passe.")]
        [DataType(DataType.Password)]
        [Compare(nameof(Password), ErrorMessage = "Les mots de passe ne correspondent pas.")]
        [Display(Name = "Confirmer le mot de passe")]
        public string ConfirmPassword { get; set; } = string.Empty;
    }
}
