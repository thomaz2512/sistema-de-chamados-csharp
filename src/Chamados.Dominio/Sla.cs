namespace Chamados.Dominio;

// SLA (Service Level Agreement, "acordo de nível de serviço"): o prazo combinado
// para resolver um chamado. Aqui o prazo depende só da prioridade e conta em
// dias corridos (inclui fim de semana) a partir da data de abertura.
// Os números ficam só aqui: domínio, telas e painel leem deste lugar.
public static class Sla
{
    public const int DiasParaAlta = 1;
    public const int DiasParaMedia = 3;
    public const int DiasParaBaixa = 5;

    // Faltando menos que isso para o prazo, o chamado aberto aparece como "Vence em breve".
    public const int HorasParaVencerEmBreve = 24;

    public static int DiasDePrazo(Prioridade prioridade) => prioridade switch
    {
        Prioridade.Alta => DiasParaAlta,
        Prioridade.Media => DiasParaMedia,
        Prioridade.Baixa => DiasParaBaixa,
        // Um valor novo no enum sem prazo aqui é erro de programação: falha logo, em vez de inventar um prazo.
        _ => throw new ArgumentOutOfRangeException(nameof(prioridade))
    };
}
