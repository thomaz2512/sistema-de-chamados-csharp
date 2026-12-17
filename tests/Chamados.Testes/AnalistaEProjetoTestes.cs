using Chamados.Dominio;

namespace Chamados.Testes;

// Regras novas: analista obrigatório ao iniciar e ao encerrar; projeto opcional.
public class AnalistaEProjetoTestes
{
    private const int Analista = 1;
    private const int OutroAnalista = 2;
    private const int Projeto = 3;
    private const string Solucao = "Troquei o cabo de rede da impressora.";

    private static Chamado NovoChamado(int? projetoId = null) =>
        new("Impressora não imprime", null, Prioridade.Media, 1, projetoId);

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Analista_SemNome_LancaRegraDeNegocio(string nome)
    {
        var erro = Assert.Throws<RegraDeNegocioException>(() => new Analista(nome, "Suporte N1"));

        Assert.Equal(Mensagens.NomeDoAnalistaObrigatorio, erro.Message);
    }

    [Fact]
    public void Analista_EquipeEmBranco_FicaSemEquipe()
    {
        var analista = new Analista("  Paula Teste ", "  ");

        Assert.Equal("Paula Teste", analista.Nome);
        Assert.Null(analista.Equipe);
    }

    [Fact]
    public void Projeto_NasceAtivo_EPodeSerConcluido()
    {
        var projeto = new Projeto("Troca de monitores", null);

        Assert.True(projeto.Ativo);
        projeto.DefinirAtivo(false);
        Assert.False(projeto.Ativo);
    }

    [Fact]
    public void Projeto_SemNome_LancaRegraDeNegocio()
    {
        var erro = Assert.Throws<RegraDeNegocioException>(() => new Projeto(" ", "descrição"));

        Assert.Equal(Mensagens.NomeDoProjetoObrigatorio, erro.Message);
    }

    [Fact]
    public void IniciarAtendimento_ComAnalista_GravaResponsavel()
    {
        var chamado = NovoChamado();

        chamado.IniciarAtendimento(Analista);

        Assert.Equal(Situacao.EmAndamento, chamado.Situacao);
        Assert.Equal(Analista, chamado.AnalistaId);
    }

    [Fact]
    public void IniciarAtendimento_SemAnalista_LancaErroEContinuaAberto()
    {
        var chamado = NovoChamado();

        var erro = Assert.Throws<RegraDeNegocioException>(() => chamado.IniciarAtendimento(0));

        Assert.Equal(Mensagens.AnalistaObrigatorio, erro.Message);
        Assert.Equal(Situacao.Aberto, chamado.Situacao);
        Assert.Null(chamado.AnalistaId);
    }

    [Fact]
    public void Encerrar_SemAnalista_LancaErroEContinuaAberto()
    {
        var chamado = NovoChamado();

        var erro = Assert.Throws<RegraDeNegocioException>(() => chamado.Encerrar(Solucao, 0));

        Assert.Equal(Mensagens.AnalistaObrigatorio, erro.Message);
        Assert.False(chamado.EstaEncerrado);
        Assert.Null(chamado.DataEncerramento);
    }

    [Fact]
    public void Encerrar_PorOutroAnalista_AtualizaResponsavel()
    {
        var chamado = NovoChamado();
        chamado.IniciarAtendimento(Analista);

        chamado.Encerrar(Solucao, OutroAnalista);

        Assert.True(chamado.EstaEncerrado);
        Assert.Equal(OutroAnalista, chamado.AnalistaId);
    }

    [Fact]
    public void Encerrar_JaEncerrado_NaoTrocaOAnalista()
    {
        var chamado = NovoChamado();
        chamado.Encerrar(Solucao, Analista);

        var erro = Assert.Throws<RegraDeNegocioException>(() => chamado.Encerrar(Solucao, OutroAnalista));

        Assert.Equal(Mensagens.ChamadoJaEncerrado, erro.Message);
        Assert.Equal(Analista, chamado.AnalistaId);
    }

    [Fact]
    public void Criar_SemProjeto_ProjetoFicaNulo()
    {
        Assert.Null(NovoChamado().ProjetoId);
    }

    [Fact]
    public void Criar_ComProjeto_GuardaOProjeto()
    {
        Assert.Equal(Projeto, NovoChamado(Projeto).ProjetoId);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Criar_ProjetoComIdImpossivel_LancaRegraDeNegocio(int projetoId)
    {
        var erro = Assert.Throws<RegraDeNegocioException>(() => NovoChamado(projetoId));

        Assert.Equal(Mensagens.ProjetoInvalido, erro.Message);
    }

    [Fact]
    public void Editar_TrocaEDepoisTiraOProjeto()
    {
        var chamado = NovoChamado(Projeto);

        chamado.Editar("Impressora não imprime", null, Prioridade.Media, 1);
        Assert.Equal(1, chamado.ProjetoId);

        chamado.Editar("Impressora não imprime", null, Prioridade.Media, null);
        Assert.Null(chamado.ProjetoId);
    }
}
