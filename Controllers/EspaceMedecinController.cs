using System.Security.Claims;
using MediBook.Data;
using MediBook.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using WebApplication2.Models;

namespace MediBook.Controllers;

[Authorize(Roles = "Medecin")]
public class EspaceMedecinController(
    AppDbContext context,
    UserManager<ApplicationUser> userManager) : Controller
{
    public async Task<IActionResult> Index()
    {
        var medecin = await GetCurrentMedecinAsync();
        if (medecin is null)
        {
            return NotFound("Aucun profil médecin n'est associé à ce compte.");
        }

        var rendezVous = await context.RendezVous
            .Where(item => item.MedecinId == medecin.Id)
            .Include(item => item.Patient)
            .OrderBy(item => item.DateHeure)
            .ToListAsync();

        var creneaux = await context.CreneauxMedecin
            .Where(item =>
                item.MedecinId == medecin.Id
                && item.DateHeure > DateTime.Now
                && !context.RendezVous.Any(rendezVous =>
                    rendezVous.CreneauId == item.Id
                    && rendezVous.Statut != StatutRendezVous.Annule))
            .OrderBy(item => item.DateHeure)
            .ToListAsync();

        return View(new EspaceMedecinViewModel
        {
            RendezVous = rendezVous,
            Creneaux = creneaux
        });
    }

    [HttpGet]
    public async Task<IActionResult> Profil()
    {
        var medecin = await GetCurrentMedecinAsync();
        if (medecin is null)
        {
            return NotFound("Aucun profil médecin n'est associé à ce compte.");
        }

        var model = new MedecinProfileViewModel
        {
            Nom = medecin.Nom,
            Prenom = medecin.Prenom,
            Telephone = medecin.Telephone,
            Cabinet = medecin.Cabinet,
            SpecialiteId = medecin.SpecialiteId
        };
        await PopulateSpecialitesAsync(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Profil(MedecinProfileViewModel model)
    {
        var medecin = await GetCurrentMedecinAsync();
        if (medecin?.User is null)
        {
            return NotFound("Aucun profil médecin n'est associé à ce compte.");
        }

        if (!await context.Specialites.AnyAsync(specialite => specialite.Id == model.SpecialiteId))
        {
            ModelState.AddModelError(
                nameof(model.SpecialiteId),
                "Veuillez choisir une spécialité valide.");
        }

        if (!ModelState.IsValid)
        {
            await PopulateSpecialitesAsync(model);
            return View(model);
        }

        medecin.Nom = model.Nom.Trim();
        medecin.Prenom = model.Prenom.Trim();
        medecin.Telephone = string.IsNullOrWhiteSpace(model.Telephone) ? null : model.Telephone.Trim();
        medecin.Cabinet = string.IsNullOrWhiteSpace(model.Cabinet) ? null : model.Cabinet.Trim();
        medecin.SpecialiteId = model.SpecialiteId;
        medecin.User.Nom = medecin.Nom;
        medecin.User.Prenom = medecin.Prenom;
        medecin.User.Telephone = medecin.Telephone;

        await using var transaction = await context.Database.BeginTransactionAsync();
        var updateResult = await userManager.UpdateAsync(medecin.User);
        if (!updateResult.Succeeded)
        {
            await transaction.RollbackAsync();
            foreach (var error in updateResult.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }

            await PopulateSpecialitesAsync(model);
            return View(model);
        }

        await context.SaveChangesAsync();
        await transaction.CommitAsync();
        TempData["SuccessMessage"] = "Votre profil a été mis à jour.";
        return RedirectToAction(nameof(Profil));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AjouterCreneau(CreneauMedecinCreateViewModel model)
    {
        var medecin = await GetCurrentMedecinAsync();
        if (medecin is null)
        {
            return NotFound("Aucun profil médecin n'est associé à ce compte.");
        }

        if (model.DateHeure.HasValue && model.DateHeure.Value <= DateTime.Now)
        {
            ModelState.AddModelError(nameof(model.DateHeure), "Le créneau doit être dans le futur.");
        }

        if (!ModelState.IsValid)
        {
            TempData["ErrorMessage"] = string.Join(
                " ",
                ModelState.Values.SelectMany(value => value.Errors).Select(error => error.ErrorMessage));
            return RedirectToAction(nameof(Index));
        }

        var creneau = new CreneauMedecin
        {
            MedecinId = medecin.Id,
            DateHeure = model.DateHeure!.Value
        };
        context.CreneauxMedecin.Add(creneau);

        try
        {
            await context.SaveChangesAsync();
        }
        catch (DbUpdateException exception)
            when (exception.GetBaseException() is SqliteException
            {
                SqliteErrorCode: 19,
                SqliteExtendedErrorCode: 2067
            })
        {
            context.Entry(creneau).State = EntityState.Detached;
            TempData["ErrorMessage"] = "Ce créneau existe déjà dans vos disponibilités.";
            return RedirectToAction(nameof(Index));
        }

        TempData["SuccessMessage"] = "Le créneau a été ajouté à vos disponibilités.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SupprimerCreneau(int id)
    {
        var medecin = await GetCurrentMedecinAsync();
        if (medecin is null)
        {
            return NotFound("Aucun profil médecin n'est associé à ce compte.");
        }

        var creneau = await context.CreneauxMedecin
            .FirstOrDefaultAsync(item =>
                item.Id == id
                && item.MedecinId == medecin.Id
                && item.DateHeure > DateTime.Now);
        if (creneau is null)
        {
            return NotFound();
        }

        if (await context.RendezVous.AnyAsync(rendezVous =>
            rendezVous.CreneauId == creneau.Id
            && rendezVous.Statut != StatutRendezVous.Annule))
        {
            TempData["ErrorMessage"] = "Ce créneau est déjà réservé et ne peut pas être supprimé.";
            return RedirectToAction(nameof(Index));
        }

        context.CreneauxMedecin.Remove(creneau);
        await context.SaveChangesAsync();
        TempData["SuccessMessage"] = "Le créneau a été supprimé.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangerStatutRendezVous(int id, StatutRendezVous statut)
    {
        if (statut is not (StatutRendezVous.Confirme or StatutRendezVous.Annule))
        {
            return BadRequest();
        }

        var medecin = await GetCurrentMedecinAsync();
        if (medecin is null)
        {
            return NotFound("Aucun profil médecin n'est associé à ce compte.");
        }

        var rendezVous = await context.RendezVous.FirstOrDefaultAsync(item =>
            item.Id == id && item.MedecinId == medecin.Id);
        if (rendezVous is null)
        {
            return NotFound();
        }

        if (rendezVous.Statut != StatutRendezVous.Planifie)
        {
            TempData["ErrorMessage"] = "Seuls les rendez-vous planifiés peuvent être confirmés ou refusés.";
            return RedirectToAction(nameof(Index));
        }

        rendezVous.Statut = statut;
        if (statut == StatutRendezVous.Annule)
        {
            rendezVous.CreneauId = null;
        }

        await context.SaveChangesAsync();
        TempData["SuccessMessage"] = statut == StatutRendezVous.Confirme
            ? "Le rendez-vous a été confirmé."
            : "Le rendez-vous a été refusé et le créneau est de nouveau disponible.";
        return RedirectToAction(nameof(Index));
    }

    private async Task<Medecin?> GetCurrentMedecinAsync()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId is null)
        {
            return null;
        }

        return await context.Medecins
            .Include(medecin => medecin.User)
            .FirstOrDefaultAsync(medecin => medecin.UserId == userId);
    }

    private async Task PopulateSpecialitesAsync(MedecinProfileViewModel model)
    {
        model.Specialites = await context.Specialites
            .OrderBy(specialite => specialite.Libelle)
            .Select(specialite => new SelectListItem
            {
                Value = specialite.Id.ToString(),
                Text = specialite.Libelle
            })
            .ToListAsync();
    }
}
