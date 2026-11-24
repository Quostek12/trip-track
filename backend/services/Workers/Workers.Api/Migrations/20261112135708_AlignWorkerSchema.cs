using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Workers.Api.Migrations
{
    /// <inheritdoc />
    public partial class AlignWorkerSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Reject incompatible existing values instead of truncating them.
            migrationBuilder.Sql("""
                DO $$
                BEGIN
                    IF EXISTS (
                        SELECT 1 FROM "Workers"
                        WHERE length("PhoneNumber") > 15 OR length("JobTitle") > 100
                    ) THEN
                        RAISE EXCEPTION 'Worker phone numbers or job titles exceed the new length limits. Correct these values before migrating.';
                    END IF;
                END $$;
                """);

            migrationBuilder.RenameColumn(
                name: "HIredAt",
                table: "Workers",
                newName: "HiredAt");

            migrationBuilder.AlterColumn<string>(
                name: "PhoneNumber",
                table: "Workers",
                type: "character varying(15)",
                maxLength: 15,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "text");

            migrationBuilder.AlterColumn<string>(
                name: "JobTitle",
                table: "Workers",
                type: "character varying(100)",
                maxLength: 100,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "text");

            migrationBuilder.CreateIndex(
                name: "IX_WorkerSchedules_WorkerId",
                table: "WorkerSchedules",
                column: "WorkerId");

            migrationBuilder.AddForeignKey(
                name: "FK_WorkerSchedules_Workers_WorkerId",
                table: "WorkerSchedules",
                column: "WorkerId",
                principalTable: "Workers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_WorkerSchedules_Workers_WorkerId",
                table: "WorkerSchedules");

            migrationBuilder.DropIndex(
                name: "IX_WorkerSchedules_WorkerId",
                table: "WorkerSchedules");

            migrationBuilder.RenameColumn(
                name: "HiredAt",
                table: "Workers",
                newName: "HIredAt");

            migrationBuilder.AlterColumn<string>(
                name: "PhoneNumber",
                table: "Workers",
                type: "text",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(15)",
                oldMaxLength: 15);

            migrationBuilder.AlterColumn<string>(
                name: "JobTitle",
                table: "Workers",
                type: "text",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100);
        }
    }
}
