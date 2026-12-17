using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ClinicBooking.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class RequireResponsiblePhysician : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Patients_Doctors_ResponsiblePhysician",
                table: "Patients");

            migrationBuilder.Sql("""
                DECLARE @DoctorId int = (SELECT TOP (1) [Id] FROM [Doctors] ORDER BY [Id]);
                IF @DoctorId IS NULL
                BEGIN
                    DECLARE @DepartmentId int =
                        (SELECT TOP (1) [Id] FROM [Departments] ORDER BY [Id]);
                    IF @DepartmentId IS NULL
                    BEGIN
                        INSERT INTO [Departments] ([Name], [Description])
                        VALUES (N'Allmänmedicin', N'Ansvarig för övriga patienter');
                        SET @DepartmentId = CONVERT(int, SCOPE_IDENTITY());
                    END;

                    INSERT INTO [Doctors]
                        ([Name], [Specialty], [Email], [PhoneNumber], [DepartmentId], [IsAvailable])
                    VALUES
                        (N'Standardläkare', N'Allmänmedicin',
                         N'ansvarig@clinic.local', N'Ej angivet', @DepartmentId, 1);
                    SET @DoctorId = CONVERT(int, SCOPE_IDENTITY());
                END;

                UPDATE [Patients]
                SET [ResponsiblePhysician] = @DoctorId
                WHERE [ResponsiblePhysician] IS NULL;
                """);

            migrationBuilder.AlterColumn<int>(
                name: "ResponsiblePhysician",
                table: "Patients",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Patients_Doctors_ResponsiblePhysician",
                table: "Patients",
                column: "ResponsiblePhysician",
                principalTable: "Doctors",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Patients_Doctors_ResponsiblePhysician",
                table: "Patients");

            migrationBuilder.AlterColumn<int>(
                name: "ResponsiblePhysician",
                table: "Patients",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AddForeignKey(
                name: "FK_Patients_Doctors_ResponsiblePhysician",
                table: "Patients",
                column: "ResponsiblePhysician",
                principalTable: "Doctors",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }
    }
}
