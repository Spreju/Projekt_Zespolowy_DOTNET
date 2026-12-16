using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Olympus.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddPodziemiaModule : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "NiciZycia",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    SmiertelnikId = table.Column<int>(type: "integer", nullable: false),
                    DlugoscNici = table.Column<int>(type: "integer", nullable: false),
                    Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Przeznaczenie = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    UzasadnienieWyroku = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    DataUtworzenia = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    DataPrzeciecia = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    DataOsadzenia = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    SedziaUserId = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NiciZycia", x => x.Id);
                    table.ForeignKey(
                        name: "FK_NiciZycia_Smiertelnicy_SmiertelnikId",
                        column: x => x.SmiertelnikId,
                        principalTable: "Smiertelnicy",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_NiciZycia_SmiertelnikId",
                table: "NiciZycia",
                column: "SmiertelnikId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "NiciZycia");
        }
    }
}
