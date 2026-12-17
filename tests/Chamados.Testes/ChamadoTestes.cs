using Chamados.Dominio;

namespace Chamados.Testes;

// Testes das regras do chamado. Cada [Fact] é um teste independente.
// Padrão usado: Arrange (preparar), Act (agir) e Assert (conferir).
public class ChamadoTestes
{
    private const int SolicitanteIdValido = 1;
    private const int AnalistaIdValido = 1;
    private const string SolucaoValida = "Troquei o cabo de rede da impressora.";

    private static Chamado CriarChamadoValido()
    {
        return new Chamado("Impressora não imprime", "Sala 2", Prioridade.Media, SolicitanteIdValido);
    }

    [Fact]
    public void Criar_ComDadosValidos_ComecaAbertoComDataDeAbertura()
    {
        var antes = DateTime.Now;

        var chamado = CriarChamadoValido();

        Assert.Equal("Impressora não imprime", chamado.Titulo);
        Assert.Equal(Situacao.Aberto, chamado.Situacao);
        Assert.InRange(chamado.DataAbertura, antes, DateTime.Now);
        Assert.Null(chamado.DataEncerramento);
        Assert.Equal(SolicitanteIdValido, chamado.SolicitanteId);
    }

    [Fact]
    public void Criar_ComObjetoSolicitante_GuardaOSolicitante()
    {
        var solicitante = new Solicitante("Ana Exemplo", "Financeiro");

        var chamado = new Chamado("Sem acesso à rede", null, Prioridade.Alta, solicitante);

        Assert.Same(solicitante, chamado.Solicitante);
        Assert.Equal(Situacao.Aberto, chamado.Situacao);
    }

    // [Theory] roda o mesmo teste com vários valores, um por [InlineData].
    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Criar_SemTitulo_LancaRegraDeNegocio(string? titulo)
    {
        var erro = Assert.Throws<RegraDeNegocioException>(
            () => new Chamado(titulo!, null, Prioridade.Baixa, SolicitanteIdValido));

        Assert.Equal(Mensagens.TituloObrigatorio, erro.Message);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Criar_SemSolicitanteId_LancaRegraDeNegocio(int solicitanteId)
    {
        var erro = Assert.Throws<RegraDeNegocioException>(
            () => new Chamado("Título", null, Prioridade.Baixa, solicitanteId));

        Assert.Equal(Mensagens.SolicitanteObrigatorio, erro.Message);
    }

    [Fact]
    public void Criar_ComSolicitanteNulo_LancaRegraDeNegocio()
    {
        Solicitante? semSolicitante = null;

        var erro = Assert.Throws<RegraDeNegocioException>(
            () => new Chamado("Título", null, Prioridade.Baixa, semSolicitante!));

        Assert.Equal(Mensagens.SolicitanteObrigatorio, erro.Message);
    }

    [Fact]
    public void Editar_ChamadoAberto_AlteraOsDados()
    {
        var chamado = CriarChamadoValido();

        chamado.Editar("  Impressora sem toner  ", "Trocar toner", Prioridade.Alta);

        Assert.Equal("Impressora sem toner", chamado.Titulo);
        Assert.Equal("Trocar toner", chamado.Descricao);
        Assert.Equal(Prioridade.Alta, chamado.Prioridade);
    }

    [Fact]
    public void Editar_ComTituloVazio_LancaRegraDeNegocio()
    {
        var chamado = CriarChamadoValido();

        var erro = Assert.Throws<RegraDeNegocioException>(
            () => chamado.Editar(" ", null, Prioridade.Baixa));

        Assert.Equal(Mensagens.TituloObrigatorio, erro.Message);
        Assert.Equal("Impressora não imprime", chamado.Titulo);
    }

    [Fact]
    public void Encerrar_ChamadoAberto_GravaDataEMudaParaEncerrado()
    {
        var chamado = CriarChamadoValido();
        var antes = DateTime.Now;

        chamado.Encerrar(SolucaoValida, AnalistaIdValido);

        Assert.Equal(Situacao.Encerrado, chamado.Situacao);
        Assert.NotNull(chamado.DataEncerramento);
        Assert.InRange(chamado.DataEncerramento.Value, antes, DateTime.Now);
    }

    [Fact]
    public void Encerrar_ChamadoEmAndamento_Funciona()
    {
        var chamado = CriarChamadoValido();
        chamado.IniciarAtendimento(AnalistaIdValido);

        chamado.Encerrar(SolucaoValida, AnalistaIdValido);

        Assert.Equal(Situacao.Encerrado, chamado.Situacao);
    }

    [Fact]
    public void Encerrar_ChamadoJaEncerrado_LancaRegraDeNegocio()
    {
        var chamado = CriarChamadoValido();
        chamado.Encerrar(SolucaoValida, AnalistaIdValido);
        var primeiraData = chamado.DataEncerramento;

        var erro = Assert.Throws<RegraDeNegocioException>(() => chamado.Encerrar("Outra solução bem diferente", AnalistaIdValido));

        Assert.Equal(Mensagens.ChamadoJaEncerrado, erro.Message);
        Assert.Equal(primeiraData, chamado.DataEncerramento);
        // A primeira solução continua valendo.
        Assert.Equal(SolucaoValida, chamado.Solucao);
    }

    // Solução obrigatória ao encerrar (pedido do João).
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("    ")]
    public void Encerrar_SemSolucao_LancaRegraDeNegocioENaoEncerra(string? solucao)
    {
        var chamado = CriarChamadoValido();

        var erro = Assert.Throws<RegraDeNegocioException>(() => chamado.Encerrar(solucao!, AnalistaIdValido));

        Assert.Equal(Mensagens.SolucaoObrigatoria, erro.Message);
        Assert.Equal(Situacao.Aberto, chamado.Situacao);
        Assert.Null(chamado.DataEncerramento);
        Assert.Null(chamado.Solucao);
    }

    [Fact]
    public void Encerrar_SolucaoCurtaDemais_LancaRegraDeNegocio()
    {
        var chamado = CriarChamadoValido();

        // "ok" com espaços em volta: depois do Trim tem só 2 caracteres.
        var erro = Assert.Throws<RegraDeNegocioException>(() => chamado.Encerrar("   ok        ", AnalistaIdValido));

        Assert.Equal(Mensagens.SolucaoMuitoCurta, erro.Message);
        Assert.False(chamado.EstaEncerrado);
    }

    [Fact]
    public void Encerrar_SolucaoLongaDemais_LancaRegraDeNegocio()
    {
        var chamado = CriarChamadoValido();

        var erro = Assert.Throws<RegraDeNegocioException>(
            () => chamado.Encerrar(new string('a', Limites.TamanhoMaximoDaSolucao + 1), AnalistaIdValido));

        Assert.Equal(Mensagens.SolucaoMuitoLonga, erro.Message);
        Assert.False(chamado.EstaEncerrado);
    }

    [Fact]
    public void Encerrar_ComSolucao_GravaSolucaoSemEspacosNasPontas()
    {
        var chamado = CriarChamadoValido();

        chamado.Encerrar("  Troquei o toner da impressora.  ", AnalistaIdValido);

        Assert.Equal("Troquei o toner da impressora.", chamado.Solucao);
    }

    [Fact]
    public void Encerrar_SolucaoComExatamenteOMinimo_Funciona()
    {
        var chamado = CriarChamadoValido();
        var solucao = new string('x', Limites.TamanhoMinimoDaSolucao);

        chamado.Encerrar(solucao, AnalistaIdValido);

        Assert.Equal(solucao, chamado.Solucao);
    }

    // As mensagens são const (precisam ser, para entrar nos atributos [MinLength] etc.),
    // então o número está escrito à mão nelas. Este teste avisa se alguém mudar Limites
    // e esquecer de mudar a mensagem.
    [Fact]
    public void MensagensDaSolucao_UsamOsMesmosNumerosDeLimites()
    {
        Assert.Contains(Limites.TamanhoMinimoDaSolucao.ToString(), Mensagens.SolucaoMuitoCurta);
        Assert.Contains(Limites.TamanhoMaximoDaSolucao.ToString(), Mensagens.SolucaoMuitoLonga);
    }

    [Fact]
    public void ChamadoNovo_NaoTemSolucao()
    {
        Assert.Null(CriarChamadoValido().Solucao);
    }

    [Fact]
    public void Editar_ChamadoEncerrado_LancaRegraDeNegocio()
    {
        var chamado = CriarChamadoValido();
        chamado.Encerrar(SolucaoValida, AnalistaIdValido);

        var erro = Assert.Throws<RegraDeNegocioException>(
            () => chamado.Editar("Outro título", null, Prioridade.Alta));

        Assert.Equal(Mensagens.ChamadoEncerradoNaoPodeSerEditado, erro.Message);
        Assert.Equal("Impressora não imprime", chamado.Titulo);
    }

    [Fact]
    public void IniciarAtendimento_ChamadoAberto_MudaParaEmAndamento()
    {
        var chamado = CriarChamadoValido();

        chamado.IniciarAtendimento(AnalistaIdValido);

        Assert.Equal(Situacao.EmAndamento, chamado.Situacao);
    }

    [Fact]
    public void IniciarAtendimento_ChamadoJaEmAndamento_LancaRegraDeNegocio()
    {
        var chamado = CriarChamadoValido();
        chamado.IniciarAtendimento(AnalistaIdValido);

        var erro = Assert.Throws<RegraDeNegocioException>(() => chamado.IniciarAtendimento(AnalistaIdValido));

        Assert.Equal(Mensagens.ChamadoJaEmAndamento, erro.Message);
    }

    [Fact]
    public void IniciarAtendimento_ChamadoEncerrado_LancaRegraDeNegocio()
    {
        var chamado = CriarChamadoValido();
        chamado.Encerrar(SolucaoValida, AnalistaIdValido);

        var erro = Assert.Throws<RegraDeNegocioException>(() => chamado.IniciarAtendimento(AnalistaIdValido));

        Assert.Equal(Mensagens.ChamadoEncerradoNaoPodeSerEditado, erro.Message);
        Assert.Equal(Situacao.Encerrado, chamado.Situacao);
    }

    // Melhoria do chamado docs/chamados/02: dias em aberto.
    // "hoje" entra como parâmetro, então o teste escolhe a data e não depende do relógio.
    [Fact]
    public void DiasEmAberto_ChamadoAberto_ContaAteHoje()
    {
        var chamado = CriarChamadoValido();
        var daquiACincoDias = chamado.DataAbertura.AddDays(5);

        Assert.Equal(5, chamado.DiasEmAberto(daquiACincoDias));
    }

    [Fact]
    public void DiasEmAberto_AbertoNoMesmoDia_RetornaZero()
    {
        var chamado = CriarChamadoValido();

        Assert.Equal(0, chamado.DiasEmAberto(chamado.DataAbertura));
    }

    [Fact]
    public void DiasEmAberto_ChamadoEncerrado_ContaAteOEncerramentoENaoAteHoje()
    {
        var chamado = CriarChamadoValido();
        chamado.Encerrar(SolucaoValida, AnalistaIdValido);
        var umMesDepois = chamado.DataAbertura.AddDays(30);

        // Encerrado no mesmo dia em que abriu: levou 0 dias, mesmo olhando um mês depois.
        Assert.Equal(0, chamado.DiasEmAberto(umMesDepois));
    }

    // Antes lançava exceção e derrubava a lista inteira (erro 500) por causa de um chamado só.
    [Fact]
    public void DiasEmAberto_HojeAntesDaAbertura_RetornaZeroSemErro()
    {
        var chamado = CriarChamadoValido();

        Assert.Equal(0, chamado.DiasEmAberto(chamado.DataAbertura.AddDays(-1)));
    }
}
