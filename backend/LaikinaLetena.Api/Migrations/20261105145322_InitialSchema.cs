using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace LaikinaLetena.Api.Migrations;

/// <inheritdoc />
public partial class InitialSchema : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.EnsureSchema(
            name: "lab1");

        migrationBuilder.CreateTable(
            name: "shelters",
            schema: "lab1",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                Name = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                Description = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                City = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                Address = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: false),
                Email = table.Column<string>(type: "character varying(254)", maxLength: 254, nullable: false),
                Phone = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_shelters", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "actors",
            schema: "lab1",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                Name = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                Email = table.Column<string>(type: "character varying(254)", maxLength: 254, nullable: false),
                Role = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                PasswordHash = table.Column<string>(type: "text", nullable: false),
                ShelterId = table.Column<long>(type: "bigint", nullable: true),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_actors", x => x.Id);
                table.ForeignKey(
                    name: "FK_actors_shelters_ShelterId",
                    column: x => x.ShelterId,
                    principalSchema: "lab1",
                    principalTable: "shelters",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "animals",
            schema: "lab1",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                ShelterId = table.Column<long>(type: "bigint", nullable: false),
                Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                Species = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                Sex = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                BirthDate = table.Column<DateOnly>(type: "date", nullable: true),
                Description = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                PhotoUrl = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                AcceptingApplications = table.Column<bool>(type: "boolean", nullable: false),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_animals", x => x.Id);
                table.ForeignKey(
                    name: "FK_animals_shelters_ShelterId",
                    column: x => x.ShelterId,
                    principalSchema: "lab1",
                    principalTable: "shelters",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "foster_applications",
            schema: "lab1",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                AnimalId = table.Column<long>(type: "bigint", nullable: false),
                ApplicantId = table.Column<long>(type: "bigint", nullable: false),
                StartDate = table.Column<DateOnly>(type: "date", nullable: false),
                EndDate = table.Column<DateOnly>(type: "date", nullable: false),
                Phone = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                Conditions = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                DecisionNote = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_foster_applications", x => x.Id);
                table.CheckConstraint("ck_application_dates", "\"EndDate\" > \"StartDate\"");
                table.CheckConstraint("ck_application_status", "\"Status\" IN ('pending','approved','rejected','cancelled','completed')");
                table.ForeignKey(
                    name: "FK_foster_applications_actors_ApplicantId",
                    column: x => x.ApplicantId,
                    principalSchema: "lab1",
                    principalTable: "actors",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_foster_applications_animals_AnimalId",
                    column: x => x.AnimalId,
                    principalSchema: "lab1",
                    principalTable: "animals",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_actors_Email",
            schema: "lab1",
            table: "actors",
            column: "Email",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_actors_ShelterId",
            schema: "lab1",
            table: "actors",
            column: "ShelterId");

        migrationBuilder.CreateIndex(
            name: "IX_animals_ShelterId",
            schema: "lab1",
            table: "animals",
            column: "ShelterId");

        migrationBuilder.CreateIndex(
            name: "IX_foster_applications_ApplicantId",
            schema: "lab1",
            table: "foster_applications",
            column: "ApplicantId");

        migrationBuilder.CreateIndex(
            name: "ux_one_approved_application",
            schema: "lab1",
            table: "foster_applications",
            column: "AnimalId",
            unique: true,
            filter: "\"Status\" = 'approved'");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "foster_applications",
            schema: "lab1");

        migrationBuilder.DropTable(
            name: "actors",
            schema: "lab1");

        migrationBuilder.DropTable(
            name: "animals",
            schema: "lab1");

        migrationBuilder.DropTable(
            name: "shelters",
            schema: "lab1");
    }
}
