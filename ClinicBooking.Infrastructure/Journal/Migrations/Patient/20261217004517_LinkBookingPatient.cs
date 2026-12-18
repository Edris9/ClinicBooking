using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ClinicBooking.Journal.Migrations.Patient
{
    /// <inheritdoc />
    public partial class LinkBookingPatient : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "BookingPatientId",
                table: "Patients",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Patients_BookingPatientId",
                table: "Patients",
                column: "BookingPatientId",
                unique: true,
                filter: "[BookingPatientId] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Patients_BookingPatientId",
                table: "Patients");

            migrationBuilder.DropColumn(
                name: "BookingPatientId",
                table: "Patients");
        }
    }
}
