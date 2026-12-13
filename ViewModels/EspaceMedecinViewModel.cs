using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using WebApplication2.Models;

namespace MediBook.ViewModels;

public class EspaceMedecinViewModel
{
    public List<RendezVous> RendezVous { get; set; } = new();

    public List<CreneauMedecin> Creneaux { get; set; } = new();

    public CreneauMedecinCreateViewModel NouveauCreneau { get; set; } = new();
}

public class CreneauMedecinCreateViewModel
{
    [Required(ErrorMessage = "Veuillez choisir une date et une heure.")]
    [DataType(DataType.DateTime)]
    public DateTime? DateHeure { get; set; }
}

public class MedecinProfileViewModel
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

    public List<SelectListItem> Specialites { get; set; } = new();
}
