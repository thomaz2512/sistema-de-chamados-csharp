using Chamados.Dominio;
using Chamados.Web.Dados;
using Microsoft.Extensions.DependencyInjection;

namespace Chamados.Testes;

// Carga dos chamados de exemplo (--carregar-exemplos).
public class DadosDeExemploTestes
{
    [Fact]
    public void Carregar_BancoNovo_InsereChamadosVariados_ERodarDeNovoNaoDuplica()
    {
        using var fabrica = new FabricaDeTestes();
        fabrica.CreateClient();
        using var escopo = fabrica.Services.CreateScope();
        var banco = escopo.ServiceProvider.GetRequiredService<AppDbContext>();
        var antes = banco.Chamados.Count();
        var agora = DateTime.Now;

        var inseridos = DadosDeExemplo.Carregar(banco, agora);
        var deNovo = DadosDeExemplo.Carregar(banco, agora);

        Assert.InRange(inseridos, 40, 60);
        Assert.Equal(0, deNovo);
        Assert.Equal(antes + inseridos, banco.Chamados.Count());

        // Mistura realista: tem de tudo um pouco para o painel mostrar.
        var chamados = banco.Chamados.ToList();
        var situacoesDoSla = chamados.Select(c => c.SituacaoSla(agora)).ToHashSet();
        Assert.Contains(SituacaoDoSla.Atrasado, situacoesDoSla);
        Assert.Contains(SituacaoDoSla.CumpridoNoPrazo, situacoesDoSla);
        Assert.Contains(SituacaoDoSla.CumpridoComAtraso, situacoesDoSla);
        Assert.All(Enum.GetValues<Situacao>(), s => Assert.Contains(chamados, c => c.Situacao == s));
        Assert.All(Enum.GetValues<Prioridade>(), p => Assert.Contains(chamados, c => c.Prioridade == p));
        Assert.Contains(chamados, c => c.ProjetoId != null);

        // Nada no futuro, encerramento depois da abertura e todo encerrado de exemplo tem analista e solução.
        Assert.All(chamados, c => Assert.True(c.DataAbertura <= agora));
        var exemplosEncerrados = chamados.Skip(antes).Where(c => c.EstaEncerrado).ToList();
        Assert.All(exemplosEncerrados, c =>
        {
            Assert.True(c.DataEncerramento > c.DataAbertura && c.DataEncerramento <= agora);
            Assert.NotNull(c.AnalistaId);
            Assert.False(string.IsNullOrWhiteSpace(c.Solucao));
        });
    }
}
