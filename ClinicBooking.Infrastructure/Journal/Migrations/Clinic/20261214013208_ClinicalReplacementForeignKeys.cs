using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ClinicBooking.Journal.Migrations.Clinic
{
    /// <inheritdoc />
    public partial class ClinicalReplacementForeignKeys : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_Visits_ReplacedById",
                table: "Visits",
                column: "ReplacedById");

            migrationBuilder.CreateIndex(
                name: "IX_Vaccinations_ReplacedById",
                table: "Vaccinations",
                column: "ReplacedById");

            migrationBuilder.CreateIndex(
                name: "IX_Referrals_ReplacedById",
                table: "Referrals",
                column: "ReplacedById");

            migrationBuilder.CreateIndex(
                name: "IX_Procedures_ReplacedById",
                table: "Procedures",
                column: "ReplacedById");

            migrationBuilder.CreateIndex(
                name: "IX_Measurements_ReplacedById",
                table: "Measurements",
                column: "ReplacedById");

            migrationBuilder.CreateIndex(
                name: "IX_Documents_ReplacedById",
                table: "Documents",
                column: "ReplacedById");

            migrationBuilder.CreateIndex(
                name: "IX_Diagnoses_ReplacedById",
                table: "Diagnoses",
                column: "ReplacedById");

            migrationBuilder.CreateIndex(
                name: "IX_Allergies_ReplacedById",
                table: "Allergies",
                column: "ReplacedById");

            migrationBuilder.AddForeignKey(
                name: "FK_Allergies_Allergies_ReplacedById",
                table: "Allergies",
                column: "ReplacedById",
                principalTable: "Allergies",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Diagnoses_Diagnoses_ReplacedById",
                table: "Diagnoses",
                column: "ReplacedById",
                principalTable: "Diagnoses",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Documents_Documents_ReplacedById",
                table: "Documents",
                column: "ReplacedById",
                principalTable: "Documents",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Measurements_Measurements_ReplacedById",
                table: "Measurements",
                column: "ReplacedById",
                principalTable: "Measurements",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Procedures_Procedures_ReplacedById",
                table: "Procedures",
                column: "ReplacedById",
                principalTable: "Procedures",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Referrals_Referrals_ReplacedById",
                table: "Referrals",
                column: "ReplacedById",
                principalTable: "Referrals",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Vaccinations_Vaccinations_ReplacedById",
                table: "Vaccinations",
                column: "ReplacedById",
                principalTable: "Vaccinations",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Visits_Visits_ReplacedById",
                table: "Visits",
                column: "ReplacedById",
                principalTable: "Visits",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Allergies_Allergies_ReplacedById",
                table: "Allergies");

            migrationBuilder.DropForeignKey(
                name: "FK_Diagnoses_Diagnoses_ReplacedById",
                table: "Diagnoses");

            migrationBuilder.DropForeignKey(
                name: "FK_Documents_Documents_ReplacedById",
                table: "Documents");

            migrationBuilder.DropForeignKey(
                name: "FK_Measurements_Measurements_ReplacedById",
                table: "Measurements");

            migrationBuilder.DropForeignKey(
                name: "FK_Procedures_Procedures_ReplacedById",
                table: "Procedures");

            migrationBuilder.DropForeignKey(
                name: "FK_Referrals_Referrals_ReplacedById",
                table: "Referrals");

            migrationBuilder.DropForeignKey(
                name: "FK_Vaccinations_Vaccinations_ReplacedById",
                table: "Vaccinations");

            migrationBuilder.DropForeignKey(
                name: "FK_Visits_Visits_ReplacedById",
                table: "Visits");

            migrationBuilder.DropIndex(
                name: "IX_Visits_ReplacedById",
                table: "Visits");

            migrationBuilder.DropIndex(
                name: "IX_Vaccinations_ReplacedById",
                table: "Vaccinations");

            migrationBuilder.DropIndex(
                name: "IX_Referrals_ReplacedById",
                table: "Referrals");

            migrationBuilder.DropIndex(
                name: "IX_Procedures_ReplacedById",
                table: "Procedures");

            migrationBuilder.DropIndex(
                name: "IX_Measurements_ReplacedById",
                table: "Measurements");

            migrationBuilder.DropIndex(
                name: "IX_Documents_ReplacedById",
                table: "Documents");

            migrationBuilder.DropIndex(
                name: "IX_Diagnoses_ReplacedById",
                table: "Diagnoses");

            migrationBuilder.DropIndex(
                name: "IX_Allergies_ReplacedById",
                table: "Allergies");
        }
    }
}
