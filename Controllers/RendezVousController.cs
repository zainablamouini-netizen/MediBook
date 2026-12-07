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
        await PopulateMedecinsAsync(model);

        if (medecinId.HasValue)
        {
            if (!model.Medecins.Any(item => item.Value == medecinId.Value.ToString()))
            {
                return NotFound();
            }

            model.MedecinId = medecinId.Value;
        }

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(AppointmentCreateViewModel model)
    {
        if (model.DateHeure.HasValue && model.DateHeure.Value <= DateTime.Now)
        {
            ModelState.AddModelError(nameof(model.DateHeure), "La date et l'heure doivent être dans le futur.");
        }

        var medecinExists = await context.Medecins.AnyAsync(medecin => medecin.Id == model.MedecinId);
        if (!medecinExists)
        {
            ModelState.AddModelError(nameof(model.MedecinId), "Le médecin sélectionné n'existe pas.");
        }

        if (!ModelState.IsValid)
        {
            await PopulateMedecinsAsync(model);
            return View(model);
        }

        var rendezVous = new RendezVous
        {
            PatientId = User.FindFirstValue(ClaimTypes.NameIdentifier)!,
            MedecinId = model.MedecinId,
            DateHeure = model.DateHeure!.Value,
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
            await PopulateMedecinsAsync(model);
            return View(model);
        }

        TempData["SuccessMessage"] = "Votre demande de rendez-vous a bien été enregistrée.";
        return RedirectToAction(nameof(Index));
    }

    private async Task PopulateMedecinsAsync(AppointmentCreateViewModel model)
    {
        model.Medecins = await context.Medecins
            .OrderBy(medecin => medecin.Nom)
            .ThenBy(medecin => medecin.Prenom)
            .Select(medecin => new SelectListItem
            {
                Value = medecin.Id.ToString(),
                Text = $"Dr {medecin.Prenom} {medecin.Nom}"
            })
            .ToListAsync();
    }
}
