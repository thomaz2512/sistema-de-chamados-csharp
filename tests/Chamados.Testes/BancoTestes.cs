using System.Net;
using Chamados.Dominio;
using Chamados.Web.Controllers.Api;
using Chamados.Web.Dados;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Chamados.Testes;

// Testes que conversam direto com o banco (SQLite temporário da FabricaDeTestes).
// Cada teste cria a própria fábrica, porque alguns alteram o banco de propósito.
public class BancoTestes
{
    private const int SolicitanteComChamados = 1;
    private const int SolicitanteSemChamados = 3;

    // Sobe o app (o que aplica a migration) e devolve um escopo para pegar o AppDbContext.
    private static IServiceScope IniciarBanco(FabricaDeTestes fabrica)
    {
        fabrica.CreateClient();
        return fabrica.Services.CreateScope();
    }

    [Fact]
    public void Seed_TemSolicitanteSemChamados()
    {
        using var fabrica = new FabricaDeTestes();
        using var escopo = IniciarBanco(fabrica);
        var banco = escopo.ServiceProvider.GetRequiredService<AppDbContext>();

        Assert.True(banco.Solicitantes.Any(s => s.Id == SolicitanteSemChamados));
        Assert.False(banco.Chamados.Any(c => c.SolicitanteId == SolicitanteSemChamados));
    }

    [Fact]
    public void ExcluirSolicitanteComChamados_DiretoNoBanco_ChaveEstrangeiraImpede()
    {
        using var fabrica = new FabricaDeTestes();
        using var escopo = IniciarBanco(fabrica);
        var banco = escopo.ServiceProvider.GetRequiredService<AppDbContext>();

        // Sem passar pela API: só a chave estrangeira (OnDelete Restrict) protege aqui.
        var solicitante = banco.Solicitantes.Find(SolicitanteComChamados)!;
        banco.Solicitantes.Remove(solicitante);

        Assert.Throws<DbUpdateException>(() => banco.SaveChanges());
    }

    [Fact]
    public void ChamadosPorSituacao_ComTextoDeSqlInjection_NaoDevolveNada()
    {
        using var fabrica = new FabricaDeTestes();
        using var escopo = IniciarBanco(fabrica);
        var banco = escopo.ServiceProvider.GetRequiredService<AppDbContext>();

        // Se o texto fosse colado no SQL, "OR '1'='1'" devolveria todos os chamados.
        // Como FromSql usa parâmetro, o banco procura uma situação com esse nome estranho e não acha.
        var resultado = banco.ChamadosPorSituacao("Aberto' OR '1'='1").ToList();

        Assert.Empty(resultado);
        Assert.NotEmpty(banco.ChamadosPorSituacao(nameof(Situacao.Aberto)).ToList());
    }

    [Fact]
    public async Task ErroInesperadoNaApi_Retorna500ProblemDetailsSemStackTrace()
    {
        using var fabrica = new FabricaDeTestes();
        var cliente = fabrica.CreateClient();
        using (var escopo = fabrica.Services.CreateScope())
        {
            // Quebra o banco de propósito: sem a tabela, o SELECT da listagem falha.
            var banco = escopo.ServiceProvider.GetRequiredService<AppDbContext>();
            banco.Database.ExecuteSql($"DROP TABLE Chamados");
        }

        var resposta = await cliente.GetAsync("/api/chamados");

        Assert.Equal(HttpStatusCode.InternalServerError, resposta.StatusCode);
        Assert.Equal("application/problem+json", resposta.Content.Headers.ContentType?.MediaType);
        var corpo = await resposta.Content.ReadAsStringAsync();
        Assert.Contains(MensagensDaApi.ErroInesperado, corpo);
        Assert.DoesNotContain("SqliteException", corpo);
        Assert.DoesNotContain(" at ", corpo);
    }
}
