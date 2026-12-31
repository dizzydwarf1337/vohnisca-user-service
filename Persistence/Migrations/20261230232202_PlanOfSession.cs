using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Persistence.Migrations
{
    /// <inheritdoc />
    public partial class PlanOfSession : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "GameSessionId",
                table: "PlannedSessions",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "PlanId",
                table: "PlannedSessions",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_PlannedSessions_CampaignId_PlanId",
                table: "PlannedSessions",
                columns: new[] { "CampaignId", "PlanId" });

            migrationBuilder.CreateIndex(
                name: "IX_PlannedSessions_GameSessionId",
                table: "PlannedSessions",
                column: "GameSessionId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_PlannedSessions_CampaignId_PlanId",
                table: "PlannedSessions");

            migrationBuilder.DropIndex(
                name: "IX_PlannedSessions_GameSessionId",
                table: "PlannedSessions");

            migrationBuilder.DropColumn(
                name: "GameSessionId",
                table: "PlannedSessions");

            migrationBuilder.DropColumn(
                name: "PlanId",
                table: "PlannedSessions");
        }
    }
}
