using Chamados.Web.ViewModels;

namespace Chamados.Testes;

// Testes do texto de tempo em aberto (melhoria do chamado docs/chamados/02).
public class TextosDaTelaTestes
{
    [Theory]
    [InlineData(0, false, "Aberto há 0 dias")]
    [InlineData(1, false, "Aberto há 1 dia")]
    [InlineData(12, false, "Aberto há 12 dias")]
    [InlineData(1, true, "Resolvido em 1 dia")]
    [InlineData(3, true, "Resolvido em 3 dias")]
    public void TempoEmAberto_UsaSingularEPluralCertos(int dias, bool estaEncerrado, string esperado)
    {
        Assert.Equal(esperado, TextosDaTela.TempoEmAberto(dias, estaEncerrado));
    }
}
