using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace MediBook.ViewModels;

public class AppointmentCreateViewModel
{
    [Range(1, int.MaxValue, ErrorMessage = "Veuillez sélectionner un créneau.")]
    public int CreneauId { get; set; }

    public int? MedecinId { get; set; }

    [StringLength(500, ErrorMessage = "Le motif ne peut pas dépasser 500 caractères.")]
    public string? Motif { get; set; }

    public List<SelectListItem> Creneaux { get; set; } = new();
}
