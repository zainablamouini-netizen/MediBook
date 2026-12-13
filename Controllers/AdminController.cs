using MediBook.Data;
using MediBook.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebApplication2.Models;

namespace MediBook.Controllers;

[Authorize(Roles = "Admin")]
public class AdminController(
    AppDbContext context,
    UserManager<ApplicationUser> userManager,
    ILogger<AdminController> logger) : Controller
{
    public async Task<IActionResult> Index()
    {
        var model = new AdminDashboardViewModel
        {
            MedecinsCount = await context.Medecins.CountAsync(),
            RendezVousCount = await context.RendezVous.CountAsync(),
            PatientsCount = (await userManager.GetUsersInRoleAsync("Patient")).Count,
            AdministrateursCount = (await userManager.GetUsersInRoleAsync("Admin")).Count
        };

        return View(model);
    }

    public async Task<IActionResult> Medecins()
    {
        var medecins = await context.Medecins
            .Include(medecin => medecin.Specialite)
            .OrderBy(medecin => medecin.Nom)
            .ThenBy(medecin => medecin.Prenom)
            .ToListAsync();

        return View(medecins);
    }

    [HttpGet]
    public async Task<IActionResult> MedecinForm(int? id)
    {
        var model = new AdminMedecinViewModel();
        if (id.HasValue)
        {
            var medecin = await context.Medecins.FindAsync(id.Value);
            if (medecin is null)
            {
                return NotFound();
            }
            model = new AdminMedecinViewModel
            {
                Id = medecin.Id,
                Nom = medecin.Nom,
                Prenom = medecin.Prenom,
                Telephone = medecin.Telephone,
                Cabinet = medecin.Cabinet,
                SpecialiteId = medecin.SpecialiteId
            };
        }

        await PopulateSpecialitesAsync(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MedecinForm(AdminMedecinViewModel model)
    {
        if (!await context.Specialites.AnyAsync(specialite => specialite.Id == model.SpecialiteId))
        {
            ModelState.AddModelError(nameof(model.SpecialiteId), "La spécialité sélectionnée n'existe pas.");
        }

        Medecin? medecin = null;
        if (model.Id > 0)
        {
            medecin = await context.Medecins.FindAsync(model.Id);
            if (medecin is null)
            {
                return NotFound();
            }
        }

        if (!ModelState.IsValid)
        {
            await PopulateSpecialitesAsync(model);
            return View(model);
        }

        medecin ??= new Medecin();
        medecin.Nom = model.Nom.Trim();
        medecin.Prenom = model.Prenom.Trim();
        medecin.Telephone = string.IsNullOrWhiteSpace(model.Telephone) ? null : model.Telephone.Trim();
        medecin.Cabinet = string.IsNullOrWhiteSpace(model.Cabinet) ? null : model.Cabinet.Trim();
        medecin.SpecialiteId = model.SpecialiteId;

        ApplicationUser? linkedUser = null;
        if (medecin.UserId is not null)
        {
            linkedUser = await userManager.FindByIdAsync(medecin.UserId);
            if (linkedUser is null)
            {
                logger.LogError("Doctor profile {DoctorId} references missing user {UserId}.", medecin.Id, medecin.UserId);
                return NotFound();
            }

            linkedUser.Nom = medecin.Nom;
            linkedUser.Prenom = medecin.Prenom;
            linkedUser.Telephone = medecin.Telephone;
        }

        await using var transaction = await context.Database.BeginTransactionAsync();
        if (linkedUser is not null)
        {
            var updateResult = await userManager.UpdateAsync(linkedUser);
            if (!updateResult.Succeeded)
            {
                await transaction.RollbackAsync();
                logger.LogError(
                    "Could not update linked doctor account {UserId}: {Errors}",
                    linkedUser.Id,
                    string.Join("; ", updateResult.Errors.Select(error => error.Description)));
                TempData["ErrorMessage"] = "Les informations du profil n'ont pas pu être mises à jour.";
                return RedirectToAction(nameof(Medecins));
            }
        }

        if (model.Id == 0)
        {
            context.Medecins.Add(medecin);
        }

        await context.SaveChangesAsync();
        await transaction.CommitAsync();
        TempData["SuccessMessage"] = model.Id == 0
            ? "Le médecin a été ajouté."
            : "Les informations du médecin ont été mises à jour.";
        return RedirectToAction(nameof(Medecins));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SupprimerMedecin(int id)
    {
        var medecin = await context.Medecins.FindAsync(id);
        if (medecin is null)
        {
            return NotFound();
        }

        if (medecin.UserId is not null)
        {
            TempData["ErrorMessage"] = "Un médecin disposant d'un compte ne peut pas être supprimé depuis l'administration.";
            return RedirectToAction(nameof(Medecins));
        }

        if (await context.RendezVous.AnyAsync(rendezVous => rendezVous.MedecinId == id))
        {
            TempData["ErrorMessage"] = "Ce médecin a des rendez-vous enregistrés et ne peut pas être supprimé.";
            return RedirectToAction(nameof(Medecins));
        }

        context.Medecins.Remove(medecin);
        try
        {
            await context.SaveChangesAsync();
        }
        catch (DbUpdateException exception)
        {
            logger.LogWarning(exception, "Could not delete doctor {DoctorId}.", id);
            TempData["ErrorMessage"] = "Le médecin n'a pas pu être supprimé. Vérifiez qu'il n'est pas utilisé ailleurs.";
            return RedirectToAction(nameof(Medecins));
        }

        TempData["SuccessMessage"] = "Le médecin a été supprimé.";
        return RedirectToAction(nameof(Medecins));
    }

    public async Task<IActionResult> RendezVous()
    {
        var rendezVous = await context.RendezVous
            .Include(item => item.Patient)
            .Include(item => item.Medecin)
            .ThenInclude(medecin => medecin.Specialite)
            .OrderByDescending(item => item.DateHeure)
            .ToListAsync();

        return View(rendezVous);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangerStatutRendezVous(int id, StatutRendezVous statut)
    {
        if (!Enum.IsDefined(typeof(StatutRendezVous), statut))
        {
            return BadRequest();
        }

        var rendezVous = await context.RendezVous.FindAsync(id);
        if (rendezVous is null)
        {
            return NotFound();
        }

        if (statut != StatutRendezVous.Annule
            && await context.RendezVous.AnyAsync(autre =>
                autre.Id != rendezVous.Id
                && autre.MedecinId == rendezVous.MedecinId
                && autre.DateHeure == rendezVous.DateHeure
                && autre.Statut != StatutRendezVous.Annule))
        {
            TempData["ErrorMessage"] = "Un autre rendez-vous réserve déjà ce créneau.";
            return RedirectToAction(nameof(RendezVous));
        }

        rendezVous.Statut = statut;
        if (statut == StatutRendezVous.Annule)
        {
            rendezVous.CreneauId = null;
        }

        await context.SaveChangesAsync();
        TempData["SuccessMessage"] = "Le statut du rendez-vous a été mis à jour.";
        return RedirectToAction(nameof(RendezVous));
    }

    public async Task<IActionResult> Utilisateurs()
    {
        var users = await userManager.Users
            .OrderBy(user => user.Email)
            .ToListAsync();
        var items = new List<AdminUserListItemViewModel>(users.Count);

        foreach (var user in users)
        {
            var roles = await userManager.GetRolesAsync(user);
            var role = roles.Contains("Admin")
                ? "Admin"
                : roles.Contains("Medecin")
                    ? "Médecin"
                    : roles.Contains("Patient") ? "Patient" : "Sans rôle";
            var name = string.Join(" ", new[] { user.Prenom, user.Nom }.Where(value => !string.IsNullOrWhiteSpace(value)));
            items.Add(new AdminUserListItemViewModel(
                user.Id,
                user.Email ?? string.Empty,
                string.IsNullOrWhiteSpace(name) ? "—" : name,
                role));
        }

        return View(items);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangerRoleUtilisateur(string id, string role)
    {
        if (role is not ("Admin" or "Patient" or "Medecin"))
        {
            return BadRequest();
        }

        if (id == userManager.GetUserId(User))
        {
            TempData["ErrorMessage"] = "Vous ne pouvez pas modifier votre propre rôle.";
            return RedirectToAction(nameof(Utilisateurs));
        }

        var user = await userManager.FindByIdAsync(id);
        if (user is null)
        {
            return NotFound();
        }

        if (role == "Medecin"
            && !await context.Medecins.AnyAsync(medecin => medecin.UserId == user.Id))
        {
            TempData["ErrorMessage"] = "Un profil médecin doit être créé avant d'attribuer ce rôle.";
            return RedirectToAction(nameof(Utilisateurs));
        }

        var existingRoles = await userManager.GetRolesAsync(user);
        if (existingRoles.Contains("Admin") && role != "Admin"
            && (await userManager.GetUsersInRoleAsync("Admin")).Count <= 1)
        {
            TempData["ErrorMessage"] = "Le dernier administrateur ne peut pas perdre ce rôle.";
            return RedirectToAction(nameof(Utilisateurs));
        }

        await using var transaction = await context.Database.BeginTransactionAsync();
        var removeResult = await userManager.RemoveFromRolesAsync(user, existingRoles);
        if (!removeResult.Succeeded)
        {
            await transaction.RollbackAsync();
            logger.LogError(
                "Could not remove roles from user {UserId}: {Errors}",
                user.Id,
                string.Join("; ", removeResult.Errors.Select(error => error.Description)));
            TempData["ErrorMessage"] = "Le rôle de l'utilisateur n'a pas pu être modifié.";
            return RedirectToAction(nameof(Utilisateurs));
        }

        var addResult = await userManager.AddToRoleAsync(user, role);
        if (!addResult.Succeeded)
        {
            await transaction.RollbackAsync();
            logger.LogError(
                "Could not assign role {Role} to user {UserId}: {Errors}",
                role,
                user.Id,
                string.Join("; ", addResult.Errors.Select(error => error.Description)));
            TempData["ErrorMessage"] = "Le rôle de l'utilisateur n'a pas pu être modifié.";
            return RedirectToAction(nameof(Utilisateurs));
        }

        var securityStampResult = await userManager.UpdateSecurityStampAsync(user);
        if (!securityStampResult.Succeeded)
        {
            await transaction.RollbackAsync();
            logger.LogError(
                "Could not refresh the security stamp for user {UserId}: {Errors}",
                user.Id,
                string.Join("; ", securityStampResult.Errors.Select(error => error.Description)));
            TempData["ErrorMessage"] = "Le rôle de l'utilisateur n'a pas pu être modifié.";
            return RedirectToAction(nameof(Utilisateurs));
        }

        await transaction.CommitAsync();
        TempData["SuccessMessage"] = "Le rôle de l'utilisateur a été mis à jour.";
        return RedirectToAction(nameof(Utilisateurs));
    }

    private async Task PopulateSpecialitesAsync(AdminMedecinViewModel model)
    {
        model.Specialites = await context.Specialites
            .OrderBy(specialite => specialite.Libelle)
            .Select(specialite => new Microsoft.AspNetCore.Mvc.Rendering.SelectListItem
            {
                Value = specialite.Id.ToString(),
                Text = specialite.Libelle
            })
            .ToListAsync();
    }
}
