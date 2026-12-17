using Chamados.Dominio;

namespace Chamados.Testes;

public class ConsultasDeChamadosTestes
{
    // Monta uma lista fictícia: 2 abertos, 1 em andamento e 1 encerrado.
    private static List<Chamado> CriarLista()
    {
        var emAndamento = new Chamado("Mouse quebrado", null, Prioridade.Baixa, 1);
        emAndamento.IniciarAtendimento(1);

        var encerrado = new Chamado("Senha expirada", null, Prioridade.Alta, 2);
        encerrado.Encerrar("Senha redefinida pelo suporte.", 1);

        return new List<Chamado>
        {
            new Chamado("Sem internet", null, Prioridade.Alta, 1),
            new Chamado("Teclado falhando", null, Prioridade.Baixa, 2),
            emAndamento,
            encerrado
        };
    }

    [Fact]
    public void FiltrarPorSituacao_Aberto_RetornaSoOsAbertos()
    {
        var resultado = ConsultasDeChamados.FiltrarPorSituacao(CriarLista(), Situacao.Aberto);

        Assert.Equal(2, resultado.Count);
        Assert.All(resultado, c => Assert.Equal(Situacao.Aberto, c.Situacao));
    }

    [Fact]
    public void FiltrarPorSituacao_EmAndamento_RetornaSoOsEmAndamento()
    {
        var resultado = ConsultasDeChamados.FiltrarPorSituacao(CriarLista(), Situacao.EmAndamento);

        var unico = Assert.Single(resultado);
        Assert.Equal("Mouse quebrado", unico.Titulo);
    }

    [Fact]
    public void FiltrarPorSituacao_ListaVazia_RetornaListaVazia()
    {
        var resultado = ConsultasDeChamados.FiltrarPorSituacao(new List<Chamado>(), Situacao.Aberto);

        Assert.Empty(resultado);
    }

    [Fact]
    public void ContarPorPrioridade_ContaCadaPrioridade()
    {
        var resultado = ConsultasDeChamados.ContarPorPrioridade(CriarLista());

        Assert.Equal(2, resultado[Prioridade.Alta]);
        Assert.Equal(2, resultado[Prioridade.Baixa]);
        Assert.False(resultado.ContainsKey(Prioridade.Media));
    }
}
