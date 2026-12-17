using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Chamados.Web.Migrations
{
    /// <inheritdoc />
    public partial class AdicionaSolucaoNoChamado : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Coluna nova e opcional (NULL): chamados abertos ainda não têm solução, e os
            // encerrados antes desta versão ficam sem ela (a tela Detalhes avisa isso).
            // Os UpdateData abaixo vêm do seed (HasData): só o chamado 3 do seed ganha texto.
            migrationBuilder.AddColumn<string>(
                name: "Solucao",
                table: "Chamados",
                type: "TEXT",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.UpdateData(
                table: "Chamados",
                keyColumn: "Id",
                keyValue: 1,
                column: "Solucao",
                value: null);

            migrationBuilder.UpdateData(
                table: "Chamados",
                keyColumn: "Id",
                keyValue: 2,
                column: "Solucao",
                value: null);

            migrationBuilder.UpdateData(
                table: "Chamados",
                keyColumn: "Id",
                keyValue: 3,
                column: "Solucao",
                value: "Instalei o leitor de PDF gratuito pela central de software e testei abrindo um arquivo de exemplo.");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Solucao",
                table: "Chamados");
        }
    }
}
