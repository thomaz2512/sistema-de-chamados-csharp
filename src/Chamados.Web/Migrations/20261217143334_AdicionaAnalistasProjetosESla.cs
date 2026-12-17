using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Chamados.Web.Migrations
{
    /// <inheritdoc />
    public partial class AdicionaAnalistasProjetosESla : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "AnalistaId",
                table: "Chamados",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ProjetoId",
                table: "Chamados",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Analistas",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Nome = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    Equipe = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Analistas", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Projetos",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Nome = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    Descricao = table.Column<string>(type: "TEXT", maxLength: 500, nullable: true),
                    Ativo = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Projetos", x => x.Id);
                });

            migrationBuilder.InsertData(
                table: "Analistas",
                columns: new[] { "Id", "Equipe", "Nome" },
                values: new object[,]
                {
                    { 1, "Suporte N1", "Paula Mendes" },
                    { 2, "Suporte N1", "Diego Martins" },
                    { 3, "Suporte N2", "Sofia Rezende" },
                    { 4, "Infraestrutura", "Tiago Barbosa" },
                    { 5, "Infraestrutura", "Rodrigo Campos" }
                });

            // Os três UpdateData abaixo foram gerados porque os chamados do seed (HasData) ganharam
            // AnalistaId e ProjetoId. Eles só gravam NULL nas duas colunas novas (que acabaram de
            // ser criadas e já estão NULL); não mexem em título, situação, solução nem datas.
            migrationBuilder.UpdateData(
                table: "Chamados",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "AnalistaId", "ProjetoId" },
                values: new object[] { null, null });

            migrationBuilder.UpdateData(
                table: "Chamados",
                keyColumn: "Id",
                keyValue: 2,
                columns: new[] { "AnalistaId", "ProjetoId" },
                values: new object[] { null, null });

            migrationBuilder.UpdateData(
                table: "Chamados",
                keyColumn: "Id",
                keyValue: 3,
                columns: new[] { "AnalistaId", "ProjetoId" },
                values: new object[] { null, null });

            migrationBuilder.InsertData(
                table: "Projetos",
                columns: new[] { "Id", "Ativo", "Descricao", "Nome" },
                values: new object[,]
                {
                    { 1, true, "Substituir as impressoras antigas dos andares.", "Troca de impressoras" },
                    { 2, true, "Levar as caixas de e-mail para o servidor novo.", "Migração de e-mail" },
                    { 3, true, "Entregar e configurar os notebooks novos.", "Novos notebooks do Financeiro" },
                    { 4, true, "Liberar VPN para quem trabalha de casa.", "Acesso remoto (VPN)" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_Chamados_AnalistaId",
                table: "Chamados",
                column: "AnalistaId");

            migrationBuilder.CreateIndex(
                name: "IX_Chamados_ProjetoId",
                table: "Chamados",
                column: "ProjetoId");

            migrationBuilder.AddForeignKey(
                name: "FK_Chamados_Analistas_AnalistaId",
                table: "Chamados",
                column: "AnalistaId",
                principalTable: "Analistas",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Chamados_Projetos_ProjetoId",
                table: "Chamados",
                column: "ProjetoId",
                principalTable: "Projetos",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Chamados_Analistas_AnalistaId",
                table: "Chamados");

            migrationBuilder.DropForeignKey(
                name: "FK_Chamados_Projetos_ProjetoId",
                table: "Chamados");

            migrationBuilder.DropTable(
                name: "Analistas");

            migrationBuilder.DropTable(
                name: "Projetos");

            migrationBuilder.DropIndex(
                name: "IX_Chamados_AnalistaId",
                table: "Chamados");

            migrationBuilder.DropIndex(
                name: "IX_Chamados_ProjetoId",
                table: "Chamados");

            migrationBuilder.DropColumn(
                name: "AnalistaId",
                table: "Chamados");

            migrationBuilder.DropColumn(
                name: "ProjetoId",
                table: "Chamados");
        }
    }
}
