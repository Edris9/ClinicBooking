using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ClinicBooking.Journal.Migrations.Patient
{
    /// <inheritdoc />
    public partial class InitialPatientJournal : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AuditLogs",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PatientId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Action = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ResourceType = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Outcome = table.Column<int>(type: "int", nullable: false),
                    OccurredAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AuditLogs", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Patients",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Identifier = table.Column<string>(type: "nvarchar(14)", maxLength: 14, nullable: false),
                    FirstName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    LastName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    BirthDate = table.Column<DateOnly>(type: "date", nullable: false),
                    ClinicId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    ModifiedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ModifiedBy = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    IsTestIdentity = table.Column<bool>(type: "bit", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Patients", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PatientCareRelationships",
                columns: table => new
                {
                    JournalPatientId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    HealthCentre = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CareContact = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ResponsiblePhysician = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Referrer = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PatientCareRelationships", x => x.JournalPatientId);
                    table.ForeignKey(
                        name: "FK_PatientCareRelationships_Patients_JournalPatientId",
                        column: x => x.JournalPatientId,
                        principalTable: "Patients",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "PatientConsents",
                columns: table => new
                {
                    JournalPatientId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SharedRecordConsent = table.Column<bool>(type: "bit", nullable: false),
                    NationalOverviewRestricted = table.Column<bool>(type: "bit", nullable: false),
                    RecordedOn = table.Column<DateOnly>(type: "date", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PatientConsents", x => x.JournalPatientId);
                    table.ForeignKey(
                        name: "FK_PatientConsents_Patients_JournalPatientId",
                        column: x => x.JournalPatientId,
                        principalTable: "Patients",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "PatientContacts",
                columns: table => new
                {
                    JournalPatientId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RegisteredAddress_Street = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    RegisteredAddress_CareOf = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    RegisteredAddress_PostalCode = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    RegisteredAddress_City = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    RegisteredAddress_Country = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    PostalAddress_Street = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    PostalAddress_CareOf = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    PostalAddress_PostalCode = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    PostalAddress_City = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    PostalAddress_Country = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    TemporaryAddress_Street = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    TemporaryAddress_CareOf = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    TemporaryAddress_PostalCode = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    TemporaryAddress_City = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    TemporaryAddress_Country = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    MobilePhone = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    HomePhone = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    WorkPhone = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Email = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    PreferredContactMethod = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    MayLeaveMessage = table.Column<bool>(type: "bit", nullable: false),
                    UnstructuredAddress = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PatientContacts", x => x.JournalPatientId);
                    table.ForeignKey(
                        name: "FK_PatientContacts_Patients_JournalPatientId",
                        column: x => x.JournalPatientId,
                        principalTable: "Patients",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "PatientCoverage",
                columns: table => new
                {
                    JournalPatientId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    HighCostProtectionUntil = table.Column<DateOnly>(type: "date", nullable: true),
                    Insurer = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PatientCoverage", x => x.JournalPatientId);
                    table.ForeignKey(
                        name: "FK_PatientCoverage_Patients_JournalPatientId",
                        column: x => x.JournalPatientId,
                        principalTable: "Patients",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "PatientDemographics",
                columns: table => new
                {
                    JournalPatientId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PreferredName = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    MiddleName = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    LegalSex = table.Column<int>(type: "int", nullable: false),
                    GenderIdentity = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    MaritalStatus = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Nationality = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    NativeLanguage = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    InterpreterRequired = table.Column<bool>(type: "bit", nullable: false),
                    InterpreterLanguage = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    DeceasedOn = table.Column<DateOnly>(type: "date", nullable: true),
                    ProtectedIdentity = table.Column<bool>(type: "bit", nullable: false),
                    HasRestriction = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PatientDemographics", x => x.JournalPatientId);
                    table.ForeignKey(
                        name: "FK_PatientDemographics_Patients_JournalPatientId",
                        column: x => x.JournalPatientId,
                        principalTable: "Patients",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "PatientFlags",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Type = table.Column<int>(type: "int", nullable: false),
                    Description = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ValidFrom = table.Column<DateOnly>(type: "date", nullable: false),
                    ValidTo = table.Column<DateOnly>(type: "date", nullable: true),
                    PatientId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PatientFlags", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PatientFlags_Patients_PatientId",
                        column: x => x.PatientId,
                        principalTable: "Patients",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "PatientNextOfKin",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Relationship = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Phone = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Email = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    MayReceiveInformation = table.Column<bool>(type: "bit", nullable: false),
                    IsRepresentative = table.Column<bool>(type: "bit", nullable: false),
                    IsEmergencyContact = table.Column<bool>(type: "bit", nullable: false),
                    PatientId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PatientNextOfKin", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PatientNextOfKin_Patients_PatientId",
                        column: x => x.PatientId,
                        principalTable: "Patients",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "PatientRepresentatives",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Type = table.Column<int>(type: "int", nullable: false),
                    Phone = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ValidFrom = table.Column<DateOnly>(type: "date", nullable: false),
                    ValidTo = table.Column<DateOnly>(type: "date", nullable: true),
                    PatientId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PatientRepresentatives", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PatientRepresentatives_Patients_PatientId",
                        column: x => x.PatientId,
                        principalTable: "Patients",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AuditLogs_PatientId_OccurredAt",
                table: "AuditLogs",
                columns: new[] { "PatientId", "OccurredAt" });

            migrationBuilder.CreateIndex(
                name: "IX_PatientFlags_PatientId",
                table: "PatientFlags",
                column: "PatientId");

            migrationBuilder.CreateIndex(
                name: "IX_PatientNextOfKin_PatientId",
                table: "PatientNextOfKin",
                column: "PatientId");

            migrationBuilder.CreateIndex(
                name: "IX_PatientRepresentatives_PatientId",
                table: "PatientRepresentatives",
                column: "PatientId");

            migrationBuilder.CreateIndex(
                name: "IX_Patients_Identifier",
                table: "Patients",
                column: "Identifier",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AuditLogs");

            migrationBuilder.DropTable(
                name: "PatientCareRelationships");

            migrationBuilder.DropTable(
                name: "PatientConsents");

            migrationBuilder.DropTable(
                name: "PatientContacts");

            migrationBuilder.DropTable(
                name: "PatientCoverage");

            migrationBuilder.DropTable(
                name: "PatientDemographics");

            migrationBuilder.DropTable(
                name: "PatientFlags");

            migrationBuilder.DropTable(
                name: "PatientNextOfKin");

            migrationBuilder.DropTable(
                name: "PatientRepresentatives");

            migrationBuilder.DropTable(
                name: "Patients");
        }
    }
}
