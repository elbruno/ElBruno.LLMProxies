using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Analytics.Api.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialAnalyticsSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "UsagePricingCards",
                columns: table => new
                {
                    Id = table.Column<long>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Provider = table.Column<string>(type: "TEXT", maxLength: 64, nullable: false),
                    Model = table.Column<string>(type: "TEXT", maxLength: 128, nullable: false),
                    Operation = table.Column<string>(type: "TEXT", maxLength: 32, nullable: false),
                    InputUsdPer1MToken = table.Column<double>(type: "REAL", nullable: false),
                    OutputUsdPer1MToken = table.Column<double>(type: "REAL", nullable: false),
                    EffectiveFromUtc = table.Column<DateTimeOffset>(type: "TEXT", nullable: false),
                    EffectiveToUtc = table.Column<DateTimeOffset>(type: "TEXT", nullable: true),
                    SourceType = table.Column<string>(type: "TEXT", maxLength: 64, nullable: false),
                    SourceReference = table.Column<string>(type: "TEXT", maxLength: 512, nullable: false),
                    SourceMetadataJson = table.Column<string>(type: "TEXT", maxLength: 4096, nullable: true),
                    IsOverride = table.Column<bool>(type: "INTEGER", nullable: false),
                    UpdatedBy = table.Column<string>(type: "TEXT", maxLength: 128, nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UsagePricingCards", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "UsageTelemetryEvents",
                columns: table => new
                {
                    Id = table.Column<long>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    IdempotencyKey = table.Column<string>(type: "TEXT", maxLength: 128, nullable: false),
                    OccurredAtUtc = table.Column<DateTimeOffset>(type: "TEXT", nullable: false),
                    IngestedAtUtc = table.Column<DateTimeOffset>(type: "TEXT", nullable: false),
                    Proxy = table.Column<string>(type: "TEXT", maxLength: 64, nullable: false),
                    Provider = table.Column<string>(type: "TEXT", maxLength: 64, nullable: false),
                    RequestModel = table.Column<string>(type: "TEXT", maxLength: 128, nullable: false),
                    ResponseModel = table.Column<string>(type: "TEXT", maxLength: 128, nullable: true),
                    TraceId = table.Column<string>(type: "TEXT", maxLength: 64, nullable: true),
                    SpanId = table.Column<string>(type: "TEXT", maxLength: 32, nullable: true),
                    Operation = table.Column<string>(type: "TEXT", maxLength: 32, nullable: false),
                    StatusCode = table.Column<int>(type: "INTEGER", nullable: true),
                    Succeeded = table.Column<bool>(type: "INTEGER", nullable: false),
                    InputTokens = table.Column<long>(type: "INTEGER", nullable: false),
                    OutputTokens = table.Column<long>(type: "INTEGER", nullable: false),
                    TotalTokens = table.Column<long>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UsageTelemetryEvents", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_UsagePricingCards_Provider_Model_EffectiveFromUtc",
                table: "UsagePricingCards",
                columns: new[] { "Provider", "Model", "EffectiveFromUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_UsagePricingCards_Provider_Model_Operation_EffectiveFromUtc_IsOverride",
                table: "UsagePricingCards",
                columns: new[] { "Provider", "Model", "Operation", "EffectiveFromUtc", "IsOverride" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_UsageTelemetryEvents_IdempotencyKey",
                table: "UsageTelemetryEvents",
                column: "IdempotencyKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_UsageTelemetryEvents_OccurredAtUtc",
                table: "UsageTelemetryEvents",
                column: "OccurredAtUtc");

            migrationBuilder.CreateIndex(
                name: "IX_UsageTelemetryEvents_Proxy_Provider_OccurredAtUtc",
                table: "UsageTelemetryEvents",
                columns: new[] { "Proxy", "Provider", "OccurredAtUtc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "UsagePricingCards");

            migrationBuilder.DropTable(
                name: "UsageTelemetryEvents");
        }
    }
}
