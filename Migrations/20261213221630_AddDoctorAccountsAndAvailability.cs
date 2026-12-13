using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MediBook.Migrations
{
    /// <inheritdoc />
    public partial class AddDoctorAccountsAndAvailability : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_RendezVous_MedecinId_DateHeure",
                table: "RendezVous");

            migrationBuilder.AddColumn<int>(
                name: "CreneauId",
                table: "RendezVous",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "UserId",
                table: "Medecins",
                type: "TEXT",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "CreneauxMedecin",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    MedecinId = table.Column<int>(type: "INTEGER", nullable: false),
                    DateHeure = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CreneauxMedecin", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CreneauxMedecin_Medecins_MedecinId",
                        column: x => x.MedecinId,
                        principalTable: "Medecins",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_RendezVous_CreneauId",
                table: "RendezVous",
                column: "CreneauId",
                unique: true,
                filter: "\"CreneauId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_RendezVous_MedecinId_DateHeure",
                table: "RendezVous",
                columns: new[] { "MedecinId", "DateHeure" },
                unique: true,
                filter: "\"Statut\" <> 'Annule'");

            migrationBuilder.CreateIndex(
                name: "IX_Medecins_UserId",
                table: "Medecins",
                column: "UserId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CreneauxMedecin_MedecinId_DateHeure",
                table: "CreneauxMedecin",
                columns: new[] { "MedecinId", "DateHeure" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Medecins_AspNetUsers_UserId",
                table: "Medecins",
                column: "UserId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_RendezVous_CreneauxMedecin_CreneauId",
                table: "RendezVous",
                column: "CreneauId",
                principalTable: "CreneauxMedecin",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Medecins_AspNetUsers_UserId",
                table: "Medecins");

            migrationBuilder.DropForeignKey(
                name: "FK_RendezVous_CreneauxMedecin_CreneauId",
                table: "RendezVous");

            migrationBuilder.DropTable(
                name: "CreneauxMedecin");

            migrationBuilder.DropIndex(
                name: "IX_RendezVous_CreneauId",
                table: "RendezVous");

            migrationBuilder.DropIndex(
                name: "IX_RendezVous_MedecinId_DateHeure",
                table: "RendezVous");

            migrationBuilder.DropIndex(
                name: "IX_Medecins_UserId",
                table: "Medecins");

            migrationBuilder.DropColumn(
                name: "CreneauId",
                table: "RendezVous");

            migrationBuilder.DropColumn(
                name: "UserId",
                table: "Medecins");

            migrationBuilder.CreateIndex(
                name: "IX_RendezVous_MedecinId_DateHeure",
                table: "RendezVous",
                columns: new[] { "MedecinId", "DateHeure" },
                unique: true);
        }
    }
}
