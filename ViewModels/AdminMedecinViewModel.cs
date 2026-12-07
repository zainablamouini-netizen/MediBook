using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace MediBook.ViewModels;

public class AdminMedecinViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Le nom est obligatoire.")]
    [StringLength(100)]
    [Display(Name = "Nom")]
    public string Nom { get; set; } = string.Empty;

    [Required(ErrorMessage = "Le prénom est obligatoire.")]
    [StringLength(100)]
    [Display(Name = "Prénom")]
    public string Prenom { get; set; } = string.Empty;

    [StringLength(50)]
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
