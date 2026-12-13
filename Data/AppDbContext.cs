using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using WebApplication2.Models;

namespace MediBook.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options)
    : IdentityDbContext<ApplicationUser>(options)
{
    public DbSet<Specialite> Specialites => Set<Specialite>();

    public DbSet<Medecin> Medecins => Set<Medecin>();

    public DbSet<RendezVous> RendezVous => Set<RendezVous>();

    public DbSet<CreneauMedecin> CreneauxMedecin => Set<CreneauMedecin>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Medecin>()
            .HasOne(medecin => medecin.User)
            .WithOne()
            .HasForeignKey<Medecin>(medecin => medecin.UserId)
            .OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<Medecin>()
            .HasIndex(medecin => medecin.UserId)
            .IsUnique();

        modelBuilder.Entity<CreneauMedecin>()
            .HasIndex(creneau => new { creneau.MedecinId, creneau.DateHeure })
            .IsUnique();

        modelBuilder.Entity<RendezVous>()
            .HasIndex(rendezVous => new { rendezVous.MedecinId, rendezVous.DateHeure })
            .IsUnique()
            .HasFilter("\"Statut\" <> 'Annule'");

        modelBuilder.Entity<RendezVous>()
            .HasIndex(rendezVous => rendezVous.CreneauId)
            .IsUnique()
            .HasFilter("\"CreneauId\" IS NOT NULL");

        modelBuilder.Entity<RendezVous>()
            .HasOne(rendezVous => rendezVous.Creneau)
            .WithMany()
            .HasForeignKey(rendezVous => rendezVous.CreneauId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<CreneauMedecin>()
            .HasOne(creneau => creneau.Medecin)
            .WithMany(medecin => medecin.Creneaux)
            .HasForeignKey(creneau => creneau.MedecinId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<RendezVous>()
            .Property(rendezVous => rendezVous.Statut)
            .HasConversion<string>();
    }
}
