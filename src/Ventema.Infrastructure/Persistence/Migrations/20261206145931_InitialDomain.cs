using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Ventema.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialDomain : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "UserProfiles",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Email = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    DisplayName = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    PreferredLanguage = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    TaxRegime = table.Column<int>(type: "integer", nullable: false),
                    DefaultVatRate = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: false),
                    DefaultSackWeightKg = table.Column<decimal>(type: "numeric(8,2)", precision: 8, scale: 2, nullable: false),
                    DefaultCrateWeightKg = table.Column<decimal>(type: "numeric(8,2)", precision: 8, scale: 2, nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserProfiles", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Fields",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OwnerId = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    AreaStremmata = table.Column<decimal>(type: "numeric(10,3)", precision: 10, scale: 3, nullable: true),
                    IsAreaFromPolygon = table.Column<bool>(type: "boolean", nullable: false),
                    PinLatitude = table.Column<double>(type: "double precision", nullable: true),
                    PinLongitude = table.Column<double>(type: "double precision", nullable: true),
                    BoundaryGeoJson = table.Column<string>(type: "jsonb", nullable: true),
                    TotalTreeCount = table.Column<int>(type: "integer", nullable: true),
                    PrimaryAgeBracket = table.Column<int>(type: "integer", nullable: false),
                    ApproximateAgeYears = table.Column<int>(type: "integer", nullable: true),
                    PrimaryVariety = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    TerrainType = table.Column<int>(type: "integer", nullable: false),
                    SoilType = table.Column<int>(type: "integer", nullable: false),
                    SoilNotes = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    RoadAccessType = table.Column<int>(type: "integer", nullable: false),
                    WetWeatherAccess = table.Column<int>(type: "integer", nullable: false),
                    CanExitDuringRain = table.Column<bool>(type: "boolean", nullable: true),
                    AccessNotes = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    HasIrrigation = table.Column<bool>(type: "boolean", nullable: false),
                    IrrigationMethod = table.Column<int>(type: "integer", nullable: false),
                    HasLimiters = table.Column<bool>(type: "boolean", nullable: false),
                    LimiterType = table.Column<int>(type: "integer", nullable: false),
                    LimiterFlowLph = table.Column<decimal>(type: "numeric(8,2)", precision: 8, scale: 2, nullable: true),
                    LimitersPerTree = table.Column<int>(type: "integer", nullable: true),
                    Notes = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Fields", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Fields_UserProfiles_OwnerId",
                        column: x => x.OwnerId,
                        principalTable: "UserProfiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "HarvestSeasons",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OwnerId = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    StartYear = table.Column<int>(type: "integer", nullable: false),
                    EndYear = table.Column<int>(type: "integer", nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    Notes = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HarvestSeasons", x => x.Id);
                    table.ForeignKey(
                        name: "FK_HarvestSeasons_UserProfiles_OwnerId",
                        column: x => x.OwnerId,
                        principalTable: "UserProfiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "FieldStakeholders",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    FieldId = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: true),
                    ExternalName = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true),
                    ExternalEmail = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    InvitationToken = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    AccessRole = table.Column<int>(type: "integer", nullable: false),
                    RelationshipType = table.Column<int>(type: "integer", nullable: false),
                    NetOilSharePercent = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: false),
                    ExpenseSharePercent = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FieldStakeholders", x => x.Id);
                    table.ForeignKey(
                        name: "FK_FieldStakeholders_Fields_FieldId",
                        column: x => x.FieldId,
                        principalTable: "Fields",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_FieldStakeholders_UserProfiles_UserId",
                        column: x => x.UserId,
                        principalTable: "UserProfiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "FieldTreeGroups",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    FieldId = table.Column<Guid>(type: "uuid", nullable: false),
                    Label = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    TreeCount = table.Column<int>(type: "integer", nullable: false),
                    AgeBracket = table.Column<int>(type: "integer", nullable: false),
                    PlantingYear = table.Column<int>(type: "integer", nullable: true),
                    Variety = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    Purpose = table.Column<int>(type: "integer", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FieldTreeGroups", x => x.Id);
                    table.ForeignKey(
                        name: "FK_FieldTreeGroups_Fields_FieldId",
                        column: x => x.FieldId,
                        principalTable: "Fields",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "FieldCareLogs",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    FieldId = table.Column<Guid>(type: "uuid", nullable: false),
                    SeasonId = table.Column<Guid>(type: "uuid", nullable: false),
                    Category = table.Column<int>(type: "integer", nullable: false),
                    TillageSubType = table.Column<int>(type: "integer", nullable: false),
                    PerformedAt = table.Column<DateOnly>(type: "date", nullable: false),
                    ProductName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    TargetPestOrPurpose = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    QuantityApplied = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: true),
                    QuantityUnit = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: true),
                    LaborDays = table.Column<decimal>(type: "numeric(8,2)", precision: 8, scale: 2, nullable: true),
                    NetCost = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    VatRate = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: false),
                    VatAmount = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    TotalCost = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    Notes = table.Column<string>(type: "character varying(1500)", maxLength: 1500, nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FieldCareLogs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_FieldCareLogs_Fields_FieldId",
                        column: x => x.FieldId,
                        principalTable: "Fields",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_FieldCareLogs_HarvestSeasons_SeasonId",
                        column: x => x.SeasonId,
                        principalTable: "HarvestSeasons",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "HarvestLogs",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    FieldId = table.Column<Guid>(type: "uuid", nullable: false),
                    SeasonId = table.Column<Guid>(type: "uuid", nullable: false),
                    LoggedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    HarvestDate = table.Column<DateOnly>(type: "date", nullable: false),
                    CrewName = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: true),
                    ContainerType = table.Column<int>(type: "integer", nullable: false),
                    ContainerCount = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: false),
                    UnitWeightKg = table.Column<decimal>(type: "numeric(8,2)", precision: 8, scale: 2, nullable: true),
                    EstimatedTotalKg = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: true),
                    DaysCount = table.Column<int>(type: "integer", nullable: false),
                    WorkersCount = table.Column<int>(type: "integer", nullable: true),
                    HasPaidWorkers = table.Column<bool>(type: "boolean", nullable: false),
                    PaidWorkerDays = table.Column<decimal>(type: "numeric(8,2)", precision: 8, scale: 2, nullable: true),
                    LaborTotalCost = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: true),
                    UnpaidFamilyWorkerDays = table.Column<decimal>(type: "numeric(8,2)", precision: 8, scale: 2, nullable: true),
                    Notes = table.Column<string>(type: "character varying(1500)", maxLength: 1500, nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HarvestLogs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_HarvestLogs_Fields_FieldId",
                        column: x => x.FieldId,
                        principalTable: "Fields",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_HarvestLogs_HarvestSeasons_SeasonId",
                        column: x => x.SeasonId,
                        principalTable: "HarvestSeasons",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_HarvestLogs_UserProfiles_LoggedByUserId",
                        column: x => x.LoggedByUserId,
                        principalTable: "UserProfiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "MillBatches",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SeasonId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    MillDate = table.Column<DateOnly>(type: "date", nullable: false),
                    MillName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    OlivesWeightKg = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    OilProducedKg = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    YieldPercent = table.Column<decimal>(type: "numeric(6,2)", precision: 6, scale: 2, nullable: false),
                    PaymentMethod = table.Column<int>(type: "integer", nullable: false),
                    MillRetainedOilKg = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    MillRetainedPercent = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: true),
                    MillCashFeeNet = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    MillCashVatAmount = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    MillCashFeeTotal = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    NetOilReceivedKg = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    QualityGrade = table.Column<int>(type: "integer", nullable: false),
                    AcidityPercent = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: true),
                    ExtractionTempClass = table.Column<int>(type: "integer", nullable: false),
                    ExtractionTempCelsius = table.Column<decimal>(type: "numeric(5,1)", precision: 5, scale: 1, nullable: true),
                    AllocationMode = table.Column<int>(type: "integer", nullable: false),
                    Notes = table.Column<string>(type: "character varying(1500)", maxLength: 1500, nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MillBatches", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MillBatches_HarvestSeasons_SeasonId",
                        column: x => x.SeasonId,
                        principalTable: "HarvestSeasons",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_MillBatches_UserProfiles_CreatedByUserId",
                        column: x => x.CreatedByUserId,
                        principalTable: "UserProfiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "OilSales",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SeasonId = table.Column<Guid>(type: "uuid", nullable: false),
                    FieldId = table.Column<Guid>(type: "uuid", nullable: true),
                    SaleDate = table.Column<DateOnly>(type: "date", nullable: false),
                    BuyerType = table.Column<int>(type: "integer", nullable: false),
                    BuyerName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    QuantityOilKg = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    PricePerKgNet = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: false),
                    SubtotalNet = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    IncludesVat = table.Column<bool>(type: "boolean", nullable: false),
                    VatRate = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: false),
                    VatAmount = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    TotalGross = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    Notes = table.Column<string>(type: "character varying(1500)", maxLength: 1500, nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OilSales", x => x.Id);
                    table.ForeignKey(
                        name: "FK_OilSales_Fields_FieldId",
                        column: x => x.FieldId,
                        principalTable: "Fields",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_OilSales_HarvestSeasons_SeasonId",
                        column: x => x.SeasonId,
                        principalTable: "HarvestSeasons",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "SeasonFieldPlans",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SeasonId = table.Column<Guid>(type: "uuid", nullable: false),
                    FieldId = table.Column<Guid>(type: "uuid", nullable: false),
                    PriorityOrder = table.Column<int>(type: "integer", nullable: false),
                    PlannedStartDate = table.Column<DateOnly>(type: "date", nullable: true),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    EstimatedSacks = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: true),
                    Notes = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SeasonFieldPlans", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SeasonFieldPlans_Fields_FieldId",
                        column: x => x.FieldId,
                        principalTable: "Fields",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_SeasonFieldPlans_HarvestSeasons_SeasonId",
                        column: x => x.SeasonId,
                        principalTable: "HarvestSeasons",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "WaterLogs",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    FieldId = table.Column<Guid>(type: "uuid", nullable: false),
                    SeasonId = table.Column<Guid>(type: "uuid", nullable: false),
                    SourceType = table.Column<int>(type: "integer", nullable: false),
                    Date = table.Column<DateOnly>(type: "date", nullable: false),
                    DurationHours = table.Column<decimal>(type: "numeric(8,2)", precision: 8, scale: 2, nullable: true),
                    WaterVolumeCubicMeters = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: true),
                    RainfallMm = table.Column<decimal>(type: "numeric(8,2)", precision: 8, scale: 2, nullable: true),
                    Cost = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: true),
                    Notes = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WaterLogs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_WaterLogs_Fields_FieldId",
                        column: x => x.FieldId,
                        principalTable: "Fields",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_WaterLogs_HarvestSeasons_SeasonId",
                        column: x => x.SeasonId,
                        principalTable: "HarvestSeasons",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "MillBatchFields",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    MillBatchId = table.Column<Guid>(type: "uuid", nullable: false),
                    FieldId = table.Column<Guid>(type: "uuid", nullable: false),
                    SharePercent = table.Column<decimal>(type: "numeric(6,3)", precision: 6, scale: 3, nullable: false),
                    AllocatedOlivesKg = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    AllocatedGrossOilKg = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    AllocatedNetOilKg = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    AllocatedCashFee = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MillBatchFields", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MillBatchFields_Fields_FieldId",
                        column: x => x.FieldId,
                        principalTable: "Fields",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MillBatchFields_MillBatches_MillBatchId",
                        column: x => x.MillBatchId,
                        principalTable: "MillBatches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_FieldCareLogs_FieldId",
                table: "FieldCareLogs",
                column: "FieldId");

            migrationBuilder.CreateIndex(
                name: "IX_FieldCareLogs_SeasonId",
                table: "FieldCareLogs",
                column: "SeasonId");

            migrationBuilder.CreateIndex(
                name: "IX_Fields_OwnerId",
                table: "Fields",
                column: "OwnerId");

            migrationBuilder.CreateIndex(
                name: "IX_FieldStakeholders_FieldId",
                table: "FieldStakeholders",
                column: "FieldId");

            migrationBuilder.CreateIndex(
                name: "IX_FieldStakeholders_UserId",
                table: "FieldStakeholders",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_FieldTreeGroups_FieldId",
                table: "FieldTreeGroups",
                column: "FieldId");

            migrationBuilder.CreateIndex(
                name: "IX_HarvestLogs_FieldId",
                table: "HarvestLogs",
                column: "FieldId");

            migrationBuilder.CreateIndex(
                name: "IX_HarvestLogs_LoggedByUserId",
                table: "HarvestLogs",
                column: "LoggedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_HarvestLogs_SeasonId_FieldId_HarvestDate",
                table: "HarvestLogs",
                columns: new[] { "SeasonId", "FieldId", "HarvestDate" });

            migrationBuilder.CreateIndex(
                name: "IX_HarvestSeasons_OwnerId_Name",
                table: "HarvestSeasons",
                columns: new[] { "OwnerId", "Name" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MillBatches_CreatedByUserId",
                table: "MillBatches",
                column: "CreatedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_MillBatches_SeasonId",
                table: "MillBatches",
                column: "SeasonId");

            migrationBuilder.CreateIndex(
                name: "IX_MillBatchFields_FieldId",
                table: "MillBatchFields",
                column: "FieldId");

            migrationBuilder.CreateIndex(
                name: "IX_MillBatchFields_MillBatchId_FieldId",
                table: "MillBatchFields",
                columns: new[] { "MillBatchId", "FieldId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_OilSales_FieldId",
                table: "OilSales",
                column: "FieldId");

            migrationBuilder.CreateIndex(
                name: "IX_OilSales_SeasonId",
                table: "OilSales",
                column: "SeasonId");

            migrationBuilder.CreateIndex(
                name: "IX_SeasonFieldPlans_FieldId",
                table: "SeasonFieldPlans",
                column: "FieldId");

            migrationBuilder.CreateIndex(
                name: "IX_SeasonFieldPlans_SeasonId_FieldId",
                table: "SeasonFieldPlans",
                columns: new[] { "SeasonId", "FieldId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_UserProfiles_Email",
                table: "UserProfiles",
                column: "Email",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_WaterLogs_FieldId",
                table: "WaterLogs",
                column: "FieldId");

            migrationBuilder.CreateIndex(
                name: "IX_WaterLogs_SeasonId",
                table: "WaterLogs",
                column: "SeasonId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "FieldCareLogs");

            migrationBuilder.DropTable(
                name: "FieldStakeholders");

            migrationBuilder.DropTable(
                name: "FieldTreeGroups");

            migrationBuilder.DropTable(
                name: "HarvestLogs");

            migrationBuilder.DropTable(
                name: "MillBatchFields");

            migrationBuilder.DropTable(
                name: "OilSales");

            migrationBuilder.DropTable(
                name: "SeasonFieldPlans");

            migrationBuilder.DropTable(
                name: "WaterLogs");

            migrationBuilder.DropTable(
                name: "MillBatches");

            migrationBuilder.DropTable(
                name: "Fields");

            migrationBuilder.DropTable(
                name: "HarvestSeasons");

            migrationBuilder.DropTable(
                name: "UserProfiles");
        }
    }
}
