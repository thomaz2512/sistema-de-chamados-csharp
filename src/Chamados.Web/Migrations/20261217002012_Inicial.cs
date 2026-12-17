using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Chamados.Web.Migrations
{
    // Migration: um "passo" de mudança no banco, gerado por "dotnet ef migrations add Inicial".
    // Up() cria as tabelas, a chave estrangeira e os dados iniciais; Down() desfaz.
    // O EF anota na tabela __EFMigrationsHistory quais migrations já foram aplicadas.
    /// <inheritdoc />
    public partial class Inicial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Solicitantes",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Nome = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    Setor = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Solicitantes", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Chamados",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Titulo = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    Descricao = table.Column<string>(type: "TEXT", maxLength: 2000, nullable: true),
                    Prioridade = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    Situacao = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    DataAbertura = table.Column<DateTime>(type: "TEXT", nullable: false),
                    DataEncerramento = table.Column<DateTime>(type: "TEXT", nullable: true),
                    SolicitanteId = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Chamados", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Chamados_Solicitantes_SolicitanteId",
                        column: x => x.SolicitanteId,
                        principalTable: "Solicitantes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "Solicitantes",
                columns: new[] { "Id", "Nome", "Setor" },
                values: new object[,]
                {
                    { 1, "Ana Souza", "Financeiro" },
                    { 2, "Carlos Lima", "Recursos Humanos" },
                    { 3, "Marina Alves", "Compras" }
                });

            migrationBuilder.InsertData(
                table: "Chamados",
                columns: new[] { "Id", "DataAbertura", "DataEncerramento", "Descricao", "Prioridade", "Situacao", "SolicitanteId", "Titulo" },
                values: new object[,]
                {
                    { 1, new DateTime(2026, 12, 1, 9, 0, 0, 0, DateTimeKind.Unspecified), null, "Impressora do 2º andar mostra erro de papel.", "Media", "Aberto", 1, "Impressora não imprime" },
                    { 2, new DateTime(2026, 12, 2, 10, 30, 0, 0, DateTimeKind.Unspecified), null, "Senha expirou e não consigo trocar.", "Alta", "EmAndamento", 2, "Sem acesso ao e-mail" },
                    { 3, new DateTime(2026, 12, 3, 14, 0, 0, 0, DateTimeKind.Unspecified), new DateTime(2026, 12, 3, 15, 15, 0, 0, DateTimeKind.Unspecified), null, "Baixa", "Encerrado", 1, "Instalar leitor de PDF" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_Chamados_SolicitanteId",
                table: "Chamados",
                column: "SolicitanteId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Chamados");

            migrationBuilder.DropTable(
                name: "Solicitantes");
        }
    }
}
