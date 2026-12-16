using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ClinicBooking.Journal.Migrations.Clinic
{
    /// <inheritdoc />
    public partial class ProtectClinicalAudit : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                EXEC(N'CREATE TRIGGER [dbo].[TR_AuditLogs_AppendOnly] ON [dbo].[AuditLogs]
                AFTER UPDATE, DELETE AS
                BEGIN
                    SET NOCOUNT ON;
                    THROW 51000, ''Audit logs are append-only.'', 1;
                END')
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP TRIGGER [dbo].[TR_AuditLogs_AppendOnly]");
        }
    }
}
