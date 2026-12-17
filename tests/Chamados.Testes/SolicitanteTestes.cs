using Chamados.Dominio;

namespace Chamados.Testes;

public class SolicitanteTestes
{
    [Fact]
    public void Criar_ComNomeESetor_ComecaSemChamados()
    {
        var solicitante = new Solicitante(" Bruno Teste ", "Compras");

        Assert.Equal("Bruno Teste", solicitante.Nome);
        Assert.Equal("Compras", solicitante.Setor);
        Assert.Empty(solicitante.Chamados);
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public void Criar_SemNome_LancaRegraDeNegocio(string nome)
    {
        var erro = Assert.Throws<RegraDeNegocioException>(() => new Solicitante(nome, "Compras"));

        Assert.Equal(Mensagens.NomeDoSolicitanteObrigatorio, erro.Message);
    }

    [Fact]
    public void Alterar_ComDadosValidos_TrocaNomeESetor()
    {
        var solicitante = new Solicitante("Bruno Teste", "Compras");

        solicitante.Alterar(" Bruno Alterado ", " Financeiro ");

        Assert.Equal("Bruno Alterado", solicitante.Nome);
        Assert.Equal("Financeiro", solicitante.Setor);
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public void Alterar_SemNome_LancaRegraDeNegocioEMantemOsDados(string nome)
    {
        var solicitante = new Solicitante("Bruno Teste", "Compras");

        var erro = Assert.Throws<RegraDeNegocioException>(() => solicitante.Alterar(nome, "RH"));

        Assert.Equal(Mensagens.NomeDoSolicitanteObrigatorio, erro.Message);
        Assert.Equal("Bruno Teste", solicitante.Nome);
        Assert.Equal("Compras", solicitante.Setor);
    }
}
