using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;

namespace Chamados.Testes;

// Sobe a aplicação para os testes de integração usando um arquivo SQLite temporário,
// e não o chamados.db de verdade. Cada classe de teste (IClassFixture) recebe a sua
// fábrica, então cada classe tem o próprio banco, criado do zero pela migration
// (o Program.cs chama Database.Migrate() ao iniciar) e já com os dados do seed.
public class FabricaDeTestes : WebApplicationFactory<Program>
{
    private readonly string _arquivoDoBanco =
        Path.Combine(Path.GetTempPath(), $"chamados-teste-{Guid.NewGuid()}.db");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // Troca a connection string do appsettings.json só durante o teste.
        builder.UseSetting("ConnectionStrings:Chamados", $"Data Source={_arquivoDoBanco}");
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);

        // O SQLite guarda conexões abertas num "pool"; é preciso fechá-las antes de apagar o arquivo.
        SqliteConnection.ClearAllPools();
        File.Delete(_arquivoDoBanco);
    }
}
