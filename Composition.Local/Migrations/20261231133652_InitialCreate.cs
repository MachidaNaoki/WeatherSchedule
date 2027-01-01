using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Composition.Migrations;

/// <inheritdoc />
public partial class _20261231133652_InitialCreate : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "LocationMasters",
            columns: table => new
            {
                Name = table.Column<string>(type: "TEXT", nullable: false),
                Latitude = table.Column<decimal>(type: "TEXT", precision: 8, scale: 6, nullable: false),
                Longitude = table.Column<decimal>(type: "TEXT", precision: 9, scale: 6, nullable: false),
                Version = table.Column<int>(type: "INTEGER", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_LocationMasters", x => x.Name);
            });

        migrationBuilder.CreateTable(
            name: "OpenMeteoWeatherCache",
            columns: table => new
            {
                Latitude = table.Column<decimal>(type: "TEXT", precision: 8, scale: 6, nullable: false),
                Longitude = table.Column<decimal>(type: "TEXT", precision: 9, scale: 6, nullable: false),
                Date = table.Column<DateOnly>(type: "TEXT", nullable: false),
                WeatherCode = table.Column<int>(type: "INTEGER", nullable: false),
                FetchedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                IsPermanent = table.Column<bool>(type: "INTEGER", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_OpenMeteoWeatherCache", x => new { x.Latitude, x.Longitude, x.Date });
            });

        migrationBuilder.CreateTable(
            name: "Schedules",
            columns: table => new
            {
                Id = table.Column<string>(type: "TEXT", nullable: false),
                Version = table.Column<int>(type: "INTEGER", nullable: false),
                Title = table.Column<string>(type: "TEXT", nullable: true),
                StartDate = table.Column<DateOnly>(type: "TEXT", nullable: false),
                StartTime = table.Column<TimeOnly>(type: "TEXT", nullable: true),
                EndDate = table.Column<DateOnly>(type: "TEXT", nullable: false),
                EndTime = table.Column<TimeOnly>(type: "TEXT", nullable: true),
                Location = table.Column<string>(type: "TEXT", nullable: true),
                Description = table.Column<string>(type: "TEXT", nullable: false),
                WarningConditionsJson = table.Column<string>(type: "TEXT", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Schedules", x => x.Id);
            });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "LocationMasters");

        migrationBuilder.DropTable(
            name: "OpenMeteoWeatherCache");

        migrationBuilder.DropTable(
            name: "Schedules");
    }
}
