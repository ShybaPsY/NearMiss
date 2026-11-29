using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NearMiss.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class Workspaces : Migration
    {
        private static readonly Guid DefaultWorkspace = new("6f1d4c3a-0000-4000-8000-000000000001");

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Workspaces",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Kind = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ExpiresAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Workspaces", x => x.Id);
                });

            // Existing rows (a real installation) move into the default workspace.
            migrationBuilder.InsertData(
                table: "Workspaces",
                columns: new[] { "Id", "Name", "Kind", "CreatedAt", "ExpiresAt" },
                values: new object[] { DefaultWorkspace, "NearMiss", "Organization", new DateTimeOffset(2026, 11, 29, 0, 0, 0, TimeSpan.Zero), null });

            migrationBuilder.AddColumn<Guid>(
                name: "WorkspaceId",
                table: "Incidents",
                type: "uuid",
                nullable: false,
                defaultValue: DefaultWorkspace);

            migrationBuilder.AddColumn<Guid>(
                name: "WorkspaceId",
                table: "IncidentEvents",
                type: "uuid",
                nullable: false,
                defaultValue: DefaultWorkspace);

            migrationBuilder.AddColumn<Guid>(
                name: "WorkspaceId",
                table: "CorrectiveActions",
                type: "uuid",
                nullable: false,
                defaultValue: DefaultWorkspace);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "TermsAcceptedAt",
                table: "AspNetUsers",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "WorkspaceId",
                table: "AspNetUsers",
                type: "uuid",
                nullable: false,
                defaultValue: DefaultWorkspace);

            // The default only fills existing rows; new rows always get their workspace from the app.
            foreach (var table in new[] { "Incidents", "IncidentEvents", "CorrectiveActions", "AspNetUsers" })
            {
                migrationBuilder.Sql($"ALTER TABLE \"{table}\" ALTER COLUMN \"WorkspaceId\" DROP DEFAULT");
            }

            migrationBuilder.CreateIndex(
                name: "IX_Incidents_WorkspaceId",
                table: "Incidents",
                column: "WorkspaceId");

            migrationBuilder.CreateIndex(
                name: "IX_IncidentEvents_WorkspaceId",
                table: "IncidentEvents",
                column: "WorkspaceId");

            migrationBuilder.CreateIndex(
                name: "IX_CorrectiveActions_WorkspaceId",
                table: "CorrectiveActions",
                column: "WorkspaceId");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUsers_WorkspaceId",
                table: "AspNetUsers",
                column: "WorkspaceId");

            migrationBuilder.CreateIndex(
                name: "IX_Workspaces_Kind_ExpiresAt",
                table: "Workspaces",
                columns: new[] { "Kind", "ExpiresAt" });

            migrationBuilder.AddForeignKey(
                name: "FK_AspNetUsers_Workspaces_WorkspaceId",
                table: "AspNetUsers",
                column: "WorkspaceId",
                principalTable: "Workspaces",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Incidents_Workspaces_WorkspaceId",
                table: "Incidents",
                column: "WorkspaceId",
                principalTable: "Workspaces",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_AspNetUsers_Workspaces_WorkspaceId",
                table: "AspNetUsers");

            migrationBuilder.DropForeignKey(
                name: "FK_Incidents_Workspaces_WorkspaceId",
                table: "Incidents");

            migrationBuilder.DropTable(
                name: "Workspaces");

            migrationBuilder.DropIndex(
                name: "IX_Incidents_WorkspaceId",
                table: "Incidents");

            migrationBuilder.DropIndex(
                name: "IX_IncidentEvents_WorkspaceId",
                table: "IncidentEvents");

            migrationBuilder.DropIndex(
                name: "IX_CorrectiveActions_WorkspaceId",
                table: "CorrectiveActions");

            migrationBuilder.DropIndex(
                name: "IX_AspNetUsers_WorkspaceId",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "WorkspaceId",
                table: "Incidents");

            migrationBuilder.DropColumn(
                name: "WorkspaceId",
                table: "IncidentEvents");

            migrationBuilder.DropColumn(
                name: "WorkspaceId",
                table: "CorrectiveActions");

            migrationBuilder.DropColumn(
                name: "TermsAcceptedAt",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "WorkspaceId",
                table: "AspNetUsers");
        }
    }
}
