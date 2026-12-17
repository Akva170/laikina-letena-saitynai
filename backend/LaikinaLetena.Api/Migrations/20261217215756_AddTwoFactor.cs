using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace LaikinaLetena.Api.Migrations;

/// <inheritdoc />
public partial class AddTwoFactor : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<bool>(
            name: "TwoFactorEnabled",
            schema: "lab1",
            table: "actors",
            type: "boolean",
            nullable: false,
            defaultValue: false);

        migrationBuilder.AddColumn<int>(
            name: "TwoFactorFailures",
            schema: "lab1",
            table: "actors",
            type: "integer",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.AddColumn<long>(
            name: "TwoFactorLastStep",
            schema: "lab1",
            table: "actors",
            type: "bigint",
            nullable: true);

        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "TwoFactorLockedUntil",
            schema: "lab1",
            table: "actors",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "TwoFactorPendingSecret",
            schema: "lab1",
            table: "actors",
            type: "character varying(1000)",
            maxLength: 1000,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "TwoFactorSecret",
            schema: "lab1",
            table: "actors",
            type: "character varying(1000)",
            maxLength: 1000,
            nullable: true);

        migrationBuilder.CreateTable(
            name: "recovery_codes",
            schema: "lab1",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                ActorId = table.Column<long>(type: "bigint", nullable: false),
                CodeHash = table.Column<byte[]>(type: "bytea", maxLength: 32, nullable: false),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                UsedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_recovery_codes", x => x.Id);
                table.ForeignKey(
                    name: "FK_recovery_codes_actors_ActorId",
                    column: x => x.ActorId,
                    principalSchema: "lab1",
                    principalTable: "actors",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_recovery_codes_ActorId_CodeHash",
            schema: "lab1",
            table: "recovery_codes",
            columns: new[] { "ActorId", "CodeHash" },
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "recovery_codes",
            schema: "lab1");

        migrationBuilder.DropColumn(
            name: "TwoFactorEnabled",
            schema: "lab1",
            table: "actors");

        migrationBuilder.DropColumn(
            name: "TwoFactorFailures",
            schema: "lab1",
            table: "actors");

        migrationBuilder.DropColumn(
            name: "TwoFactorLastStep",
            schema: "lab1",
            table: "actors");

        migrationBuilder.DropColumn(
            name: "TwoFactorLockedUntil",
            schema: "lab1",
            table: "actors");

        migrationBuilder.DropColumn(
            name: "TwoFactorPendingSecret",
            schema: "lab1",
            table: "actors");

        migrationBuilder.DropColumn(
            name: "TwoFactorSecret",
            schema: "lab1",
            table: "actors");
    }
}
