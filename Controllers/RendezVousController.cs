using System.Security.Claims;
using MediBook.Data;
using MediBook.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Microsoft.Data.Sqlite;
using WebApplication2.Models;

namespace MediBook.Controllers;

[Authorize(Roles = "Patient")]
public class RendezVousController(AppDbContext context) : Controller
{
    public async Task<IActionResult> Index()
    {
        var patientId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var rendezVous = await context.RendezVous
            .Where(item => item.PatientId == patientId)
            .Include(item => item.Medecin)
            .ThenInclude(medecin => medecin.Specialite)
            .OrderBy(item => item.DateHeure)
            .ToListAsync();

        return View(rendezVous);
    }

    [HttpGet]
    public async Task<IActionResult> Create(int? medecinId)
    {
        var model = new AppointmentCreateViewModel();
        if (medecinId.HasValue)
        {
            if (!await context.Medecins.AnyAsync(medecin => medecin.Id == medecinId.Value))
            {
                return NotFound();
            }
        }

        model.MedecinId = medecinId;
        await PopulateCreneauxAsync(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(AppointmentCreateViewModel model)
    {
        if (model.MedecinId.HasValue
            && !await context.Medecins.AnyAsync(medecin => medecin.Id == model.MedecinId.Value))
        {
            ModelState.AddModelError(nameof(model.MedecinId), "Le médecin sélectionné n'existe pas.");
        }

        var creneau = await context.CreneauxMedecin
            .Include(item => item.Medecin)
            .FirstOrDefaultAsync(item =>
                item.Id == model.CreneauId
                && item.DateHeure > DateTime.Now
                && (!model.MedecinId.HasValue || item.MedecinId == model.MedecinId.Value)
                && !context.RendezVous.Any(rendezVous =>
                    rendezVous.CreneauId == item.Id
                    && rendezVous.Statut != StatutRendezVous.Annule));
        if (creneau is null)
        {
            ModelState.AddModelError(
                nameof(model.CreneauId),
                "Ce créneau n'est plus disponible. Veuillez en choisir un autre.");
        }

        if (!ModelState.IsValid)
        {
            await PopulateCreneauxAsync(model);
            return View(model);
        }

        var rendezVous = new RendezVous
        {
            PatientId = User.FindFirstValue(ClaimTypes.NameIdentifier)!,
            MedecinId = creneau!.MedecinId,
            CreneauId = creneau.Id,
            DateHeure = creneau.DateHeure,
            Motif = string.IsNullOrWhiteSpace(model.Motif) ? null : model.Motif.Trim()
        };

        context.RendezVous.Add(rendezVous);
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
            context.Entry(rendezVous).State = EntityState.Detached;
            ModelState.AddModelError(string.Empty, "Ce créneau vient d'être réservé. Veuillez en choisir un autre.");
            await PopulateCreneauxAsync(model);
            return View(model);
        }

        TempData["SuccessMessage"] = "Votre demande de rendez-vous a bien été enregistrée.";
        return RedirectToAction(nameof(Index));
    }

    private async Task PopulateCreneauxAsync(AppointmentCreateViewModel model)
    {
        var query = context.CreneauxMedecin
            .Include(creneau => creneau.Medecin)
            .Where(creneau =>
                creneau.DateHeure > DateTime.Now
                && !context.RendezVous.Any(rendezVous =>
                    rendezVous.CreneauId == creneau.Id
                    && rendezVous.Statut != StatutRendezVous.Annule));

        if (model.MedecinId.HasValue)
        {
            query = query.Where(creneau => creneau.MedecinId == model.MedecinId.Value);
        }

        model.Creneaux = await query
            .OrderBy(creneau => creneau.DateHeure)
            .Select(creneau => new SelectListItem
            {
                Value = creneau.Id.ToString(),
                Text = $"Dr {creneau.Medecin.Prenom} {creneau.Medecin.Nom} — {creneau.DateHeure:dd/MM/yyyy HH:mm}"
            })
            .ToListAsync();
    }
}
