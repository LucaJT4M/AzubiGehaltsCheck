using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AzubiGehaltsCheck.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class ProfileChangesMigration : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<decimal>(
                name: "CommuteKm",
                table: "Profiles",
                type: "numeric(7,2)",
                precision: 7,
                scale: 2,
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer");

            migrationBuilder.AddColumn<bool>(
                name: "ChildrenInHousehold",
                table: "Profiles",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "IsMarried",
                table: "Profiles",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "PreviousQualification",
                table: "Profiles",
                type: "boolean",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ChildrenInHousehold",
                table: "Profiles");

            migrationBuilder.DropColumn(
                name: "IsMarried",
                table: "Profiles");

            migrationBuilder.DropColumn(
                name: "PreviousQualification",
                table: "Profiles");

            migrationBuilder.AlterColumn<int>(
                name: "CommuteKm",
                table: "Profiles",
                type: "integer",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(7,2)",
                oldPrecision: 7,
                oldScale: 2);
        }
    }
}
