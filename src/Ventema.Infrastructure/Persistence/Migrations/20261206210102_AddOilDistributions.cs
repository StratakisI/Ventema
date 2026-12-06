using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Ventema.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddOilDistributions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "OilDistributions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SeasonId = table.Column<Guid>(type: "uuid", nullable: false),
                    FieldId = table.Column<Guid>(type: "uuid", nullable: false),
                    DistributionType = table.Column<int>(type: "integer", nullable: false),
                    StakeholderId = table.Column<Guid>(type: "uuid", nullable: true),
                    RecipientName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    DeliveryDate = table.Column<DateOnly>(type: "date", nullable: false),
                    QuantityOilKg = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    Notes = table.Column<string>(type: "character varying(1500)", maxLength: 1500, nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OilDistributions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_OilDistributions_Fields_FieldId",
                        column: x => x.FieldId,
                        principalTable: "Fields",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_OilDistributions_HarvestSeasons_SeasonId",
                        column: x => x.SeasonId,
                        principalTable: "HarvestSeasons",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_OilDistributions_FieldId",
                table: "OilDistributions",
                column: "FieldId");

            migrationBuilder.CreateIndex(
                name: "IX_OilDistributions_SeasonId_FieldId",
                table: "OilDistributions",
                columns: new[] { "SeasonId", "FieldId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "OilDistributions");
        }
    }
}
