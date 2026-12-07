using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace MediBook.ViewModels;

public class AppointmentCreateViewModel
{
    [Range(1, int.MaxValue, ErrorMessage = "Veuillez sélectionner un médecin.")]
    public int MedecinId { get; set; }

    [Required(ErrorMessage = "Veuillez choisir une date et une heure.")]
    [DataType(DataType.DateTime)]
    public DateTime? DateHeure { get; set; }

    [StringLength(500, ErrorMessage = "Le motif ne peut pas dépasser 500 caractères.")]
    public string? Motif { get; set; }

    public List<SelectListItem> Medecins { get; set; } = new();
}
