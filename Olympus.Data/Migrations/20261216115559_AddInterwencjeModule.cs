using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Olympus.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddInterwencjeModule : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Interwencje",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Typ = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    Opis = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    Kraina = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    CzyGlobalna = table.Column<bool>(type: "boolean", nullable: false),
                    Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    KomentarzZeusa = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    DataUtworzenia = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    DataRozpatrzenia = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    BogId = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Interwencje", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Interwencje_Bogowie_BogId",
                        column: x => x.BogId,
                        principalTable: "Bogowie",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Interwencje_BogId",
                table: "Interwencje",
                column: "BogId");

            migrationBuilder.CreateIndex(
                name: "IX_Interwencje_Status",
                table: "Interwencje",
                column: "Status");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Interwencje");
        }
    }
}
