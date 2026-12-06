using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Ventema.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddSeasonMills : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "SeasonMillId",
                table: "MillBatches",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "SeasonMills",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SeasonId = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Location = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    DefaultPaymentMethod = table.Column<int>(type: "integer", nullable: false),
                    DefaultRetainedPercent = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: true),
                    DefaultCashRatePerKgOlives = table.Column<decimal>(type: "numeric(8,4)", precision: 8, scale: 4, nullable: true),
                    DefaultCashVatRate = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: false),
                    DefaultExtractionTempClass = table.Column<int>(type: "integer", nullable: false),
                    Notes = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SeasonMills", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SeasonMills_HarvestSeasons_SeasonId",
                        column: x => x.SeasonId,
                        principalTable: "HarvestSeasons",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_MillBatches_SeasonMillId",
                table: "MillBatches",
                column: "SeasonMillId");

            migrationBuilder.CreateIndex(
                name: "IX_SeasonMills_SeasonId_Name",
                table: "SeasonMills",
                columns: new[] { "SeasonId", "Name" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_MillBatches_SeasonMills_SeasonMillId",
                table: "MillBatches",
                column: "SeasonMillId",
                principalTable: "SeasonMills",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_MillBatches_SeasonMills_SeasonMillId",
                table: "MillBatches");

            migrationBuilder.DropTable(
                name: "SeasonMills");

            migrationBuilder.DropIndex(
                name: "IX_MillBatches_SeasonMillId",
                table: "MillBatches");

            migrationBuilder.DropColumn(
                name: "SeasonMillId",
                table: "MillBatches");
        }
    }
}
