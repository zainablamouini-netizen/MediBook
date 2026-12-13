using System.ComponentModel.DataAnnotations;

namespace WebApplication2.Models;

public class CreneauMedecin
{
    public int Id { get; set; }

    public int MedecinId { get; set; }

    public Medecin Medecin { get; set; } = null!;

    [Required]
    public DateTime DateHeure { get; set; }
}
