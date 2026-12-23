using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Nomine.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class AdicionarMateriaisESessoesEstudo : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "MateriaisEstudo",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TopicoId = table.Column<int>(type: "int", nullable: false),
                    Tipo = table.Column<int>(type: "int", nullable: false),
                    Nome = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    TotalUnidades = table.Column<int>(type: "int", nullable: false),
                    UrlExterna = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Ordem = table.Column<int>(type: "int", nullable: false),
                    CriadoEmUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    AtualizadoEmUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MateriaisEstudo", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MateriaisEstudo_Topicos_TopicoId",
                        column: x => x.TopicoId,
                        principalTable: "Topicos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "SessoesEstudo",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ConcursoId = table.Column<int>(type: "int", nullable: false),
                    TopicoId = table.Column<int>(type: "int", nullable: false),
                    MaterialEstudoId = table.Column<int>(type: "int", nullable: true),
                    TipoAtividade = table.Column<int>(type: "int", nullable: false),
                    DataSessao = table.Column<DateOnly>(type: "date", nullable: false),
                    DuracaoMinutos = table.Column<int>(type: "int", nullable: false),
                    PaginaInicial = table.Column<int>(type: "int", nullable: true),
                    PaginaFinal = table.Column<int>(type: "int", nullable: true),
                    QuestoesFeitas = table.Column<int>(type: "int", nullable: true),
                    QuestoesAcertadas = table.Column<int>(type: "int", nullable: true),
                    CriadoEmUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    AtualizadoEmUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SessoesEstudo", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SessoesEstudo_Concursos_ConcursoId",
                        column: x => x.ConcursoId,
                        principalTable: "Concursos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SessoesEstudo_MateriaisEstudo_MaterialEstudoId",
                        column: x => x.MaterialEstudoId,
                        principalTable: "MateriaisEstudo",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SessoesEstudo_Topicos_TopicoId",
                        column: x => x.TopicoId,
                        principalTable: "Topicos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_MateriaisEstudo_TopicoId_Ordem",
                table: "MateriaisEstudo",
                columns: new[] { "TopicoId", "Ordem" });

            migrationBuilder.CreateIndex(
                name: "IX_SessoesEstudo_ConcursoId_DataSessao",
                table: "SessoesEstudo",
                columns: new[] { "ConcursoId", "DataSessao" },
                descending: new[] { false, true });

            migrationBuilder.CreateIndex(
                name: "IX_SessoesEstudo_ConcursoId_TopicoId",
                table: "SessoesEstudo",
                columns: new[] { "ConcursoId", "TopicoId" });

            migrationBuilder.CreateIndex(
                name: "IX_SessoesEstudo_MaterialEstudoId",
                table: "SessoesEstudo",
                column: "MaterialEstudoId");

            migrationBuilder.CreateIndex(
                name: "IX_SessoesEstudo_TopicoId",
                table: "SessoesEstudo",
                column: "TopicoId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SessoesEstudo");

            migrationBuilder.DropTable(
                name: "MateriaisEstudo");
        }
    }
}
