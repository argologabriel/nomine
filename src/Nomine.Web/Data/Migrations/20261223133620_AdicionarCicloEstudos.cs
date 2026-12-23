using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Nomine.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class AdicionarCicloEstudos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "PausadaNoCiclo",
                table: "Materias",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "CiclosEstudo",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ConcursoId = table.Column<int>(type: "int", nullable: false),
                    BlocoAtualId = table.Column<int>(type: "int", nullable: true),
                    NumeroVolta = table.Column<int>(type: "int", nullable: false, defaultValue: 1),
                    AtualizadoEmUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CiclosEstudo", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CiclosEstudo_Concursos_ConcursoId",
                        column: x => x.ConcursoId,
                        principalTable: "Concursos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "BlocosCiclo",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CicloEstudoId = table.Column<int>(type: "int", nullable: false),
                    MateriaId = table.Column<int>(type: "int", nullable: false),
                    DuracaoMinutos = table.Column<int>(type: "int", nullable: false),
                    Ordem = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BlocosCiclo", x => x.Id);
                    table.ForeignKey(
                        name: "FK_BlocosCiclo_CiclosEstudo_CicloEstudoId",
                        column: x => x.CicloEstudoId,
                        principalTable: "CiclosEstudo",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_BlocosCiclo_Materias_MateriaId",
                        column: x => x.MateriaId,
                        principalTable: "Materias",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_BlocosCiclo_CicloEstudoId_Ordem",
                table: "BlocosCiclo",
                columns: new[] { "CicloEstudoId", "Ordem" });

            migrationBuilder.CreateIndex(
                name: "IX_BlocosCiclo_MateriaId",
                table: "BlocosCiclo",
                column: "MateriaId");

            migrationBuilder.CreateIndex(
                name: "IX_CiclosEstudo_ConcursoId",
                table: "CiclosEstudo",
                column: "ConcursoId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "BlocosCiclo");

            migrationBuilder.DropTable(
                name: "CiclosEstudo");

            migrationBuilder.DropColumn(
                name: "PausadaNoCiclo",
                table: "Materias");
        }
    }
}
