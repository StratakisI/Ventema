using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Ventema.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddFieldOwnershipType : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "AnnualRentCash",
                table: "Fields",
                type: "numeric(12,2)",
                precision: 12,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "LandlordName",
                table: "Fields",
                type: "character varying(150)",
                maxLength: 150,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "OwnershipType",
                table: "Fields",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<decimal>(
                name: "RentOilKgPerTree",
                table: "Fields",
                type: "numeric(8,3)",
                precision: 8,
                scale: 3,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AnnualRentCash",
                table: "Fields");

            migrationBuilder.DropColumn(
                name: "LandlordName",
                table: "Fields");

            migrationBuilder.DropColumn(
                name: "OwnershipType",
                table: "Fields");

            migrationBuilder.DropColumn(
                name: "RentOilKgPerTree",
                table: "Fields");
        }
    }
}
