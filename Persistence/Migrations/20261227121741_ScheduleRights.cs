using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ScheduleRights : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Rights",
                table: "PartyMembers",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            // The game masters have them all; a co-master's come with the next change of the campaign's membership.
            migrationBuilder.Sql("""UPDATE "PartyMembers" SET "Rights" = 15 WHERE "Role" = 2""");

            migrationBuilder.DropColumn(
                name: "CanPlan",
                table: "PartyMembers");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "CanPlan",
                table: "PartyMembers",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.Sql("""UPDATE "PartyMembers" SET "CanPlan" = "Rights" & 1 = 1""");

            migrationBuilder.DropColumn(
                name: "Rights",
                table: "PartyMembers");
        }
    }
}
