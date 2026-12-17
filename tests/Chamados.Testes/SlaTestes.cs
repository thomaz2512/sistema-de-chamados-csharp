using Chamados.Dominio;

namespace Chamados.Testes;

// Regras do SLA (Sla.cs e Chamado.SituacaoSla). "agora" é sempre escolhido pelo teste.
public class SlaTestes
{
    private static readonly DateTime Abertura = new(2026, 12, 7, 9, 0, 0);

    [Theory]
    [InlineData(Prioridade.Alta, 1)]
    [InlineData(Prioridade.Media, 3)]
    [InlineData(Prioridade.Baixa, 5)]
    public void PrazoSla_ContaDiasCorridosDaPrioridadeAPartirDaAbertura(Prioridade prioridade, int dias)
    {
        var chamado = DatasDeTeste.ChamadoCom(prioridade, Abertura);

        Assert.Equal(dias, Sla.DiasDePrazo(prioridade));
        Assert.Equal(Abertura.AddDays(dias), chamado.PrazoSla);
    }

    [Theory]
    [InlineData(Prioridade.Alta)]
    [InlineData(Prioridade.Media)]
    [InlineData(Prioridade.Baixa)]
    public void SituacaoSla_Aberto_MudaConformeOTempoPassa(Prioridade prioridade)
    {
        var chamado = DatasDeTeste.ChamadoCom(prioridade, Abertura);
        var prazo = chamado.PrazoSla;
        var umDia = TimeSpan.FromHours(Sla.HorasParaVencerEmBreve);

        // Faltando exatamente 24 h ainda está "dentro do prazo"; 1 segundo depois, "vence em breve".
        Assert.Equal(SituacaoDoSla.DentroDoPrazo, chamado.SituacaoSla(prazo - umDia));
        Assert.Equal(SituacaoDoSla.VenceEmBreve, chamado.SituacaoSla(prazo - umDia + TimeSpan.FromSeconds(1)));
        // Borda exata: no instante do prazo ainda não está atrasado.
        Assert.Equal(SituacaoDoSla.VenceEmBreve, chamado.SituacaoSla(prazo));
        Assert.Equal(SituacaoDoSla.Atrasado, chamado.SituacaoSla(prazo.AddSeconds(1)));
    }

    [Fact]
    public void SituacaoSla_MediaAbertaNoPrimeiroDia_DentroDoPrazo()
    {
        var chamado = DatasDeTeste.ChamadoCom(Prioridade.Media, Abertura);

        Assert.Equal(SituacaoDoSla.DentroDoPrazo, chamado.SituacaoSla(Abertura.AddHours(2)));
    }

    [Theory]
    [InlineData(Prioridade.Alta)]
    [InlineData(Prioridade.Media)]
    [InlineData(Prioridade.Baixa)]
    public void SituacaoSla_EncerradoExatamenteNoPrazo_CumpridoNoPrazo(Prioridade prioridade)
    {
        var prazo = Abertura.AddDays(Sla.DiasDePrazo(prioridade));
        var chamado = DatasDeTeste.ChamadoCom(prioridade, Abertura, encerramento: prazo);

        // Olhando muito depois, continua "no prazo": vale a data de encerramento, não o "agora".
        Assert.Equal(SituacaoDoSla.CumpridoNoPrazo, chamado.SituacaoSla(prazo.AddDays(30)));
    }

    [Theory]
    [InlineData(Prioridade.Alta)]
    [InlineData(Prioridade.Media)]
    [InlineData(Prioridade.Baixa)]
    public void SituacaoSla_EncerradoDepoisDoPrazo_CumpridoComAtraso(Prioridade prioridade)
    {
        var prazo = Abertura.AddDays(Sla.DiasDePrazo(prioridade));
        var chamado = DatasDeTeste.ChamadoCom(prioridade, Abertura, encerramento: prazo.AddMinutes(1));

        Assert.Equal(SituacaoDoSla.CumpridoComAtraso, chamado.SituacaoSla(prazo.AddDays(30)));
        Assert.Equal(TimeSpan.FromMinutes(1), chamado.Atraso(prazo.AddDays(30)));
    }

    [Fact]
    public void Atraso_AbertoDoisDiasDepoisDoPrazo_DoisDias()
    {
        var chamado = DatasDeTeste.ChamadoCom(Prioridade.Alta, Abertura);

        Assert.Equal(TimeSpan.FromDays(2), chamado.Atraso(chamado.PrazoSla.AddDays(2)));
        Assert.Equal(TimeSpan.Zero, chamado.Atraso(Abertura));
    }

    // Mesmo cuidado do DiasEmAberto: data de abertura no futuro não pode derrubar a tela.
    [Fact]
    public void SituacaoSla_AberturaNoFuturo_DentroDoPrazoSemErro()
    {
        var agora = new DateTime(2026, 12, 17, 10, 0, 0);
        var chamado = DatasDeTeste.ChamadoCom(Prioridade.Alta, agora.AddDays(3));

        Assert.Equal(SituacaoDoSla.DentroDoPrazo, chamado.SituacaoSla(agora));
        Assert.Equal(TimeSpan.Zero, chamado.Atraso(agora));
        Assert.Equal(0, chamado.DiasEmAberto(agora));
    }

    [Fact]
    public void TempoDeResolucao_SoExisteDepoisDeEncerrado()
    {
        var aberto = DatasDeTeste.ChamadoCom(Prioridade.Baixa, Abertura);
        var encerrado = DatasDeTeste.ChamadoCom(Prioridade.Baixa, Abertura, encerramento: Abertura.AddHours(36));

        Assert.Null(aberto.TempoDeResolucao);
        Assert.Equal(1.5, encerrado.TempoDeResolucao!.Value.TotalDays);
    }
}
