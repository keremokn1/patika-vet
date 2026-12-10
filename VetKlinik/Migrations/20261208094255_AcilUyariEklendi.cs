using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VetKlinik.Migrations
{
    /// <inheritdoc />
    public partial class AcilUyariEklendi : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AcilUyarilar",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Durum = table.Column<string>(type: "TEXT", maxLength: 30, nullable: false),
                    Telefon = table.Column<string>(type: "TEXT", maxLength: 11, nullable: false),
                    Not = table.Column<string>(type: "TEXT", maxLength: 140, nullable: true),
                    Olusturma = table.Column<DateTime>(type: "TEXT", nullable: false),
                    Gorulme = table.Column<DateTime>(type: "TEXT", nullable: true),
                    GorenKullaniciId = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AcilUyarilar", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AcilUyarilar_AspNetUsers_GorenKullaniciId",
                        column: x => x.GorenKullaniciId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AcilUyarilar_GorenKullaniciId",
                table: "AcilUyarilar",
                column: "GorenKullaniciId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AcilUyarilar");
        }
    }
}
