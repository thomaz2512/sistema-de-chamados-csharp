namespace Chamados.Dominio;

// Situação do chamado em relação ao prazo de atendimento (SLA).
// As três primeiras valem para chamados ainda não encerrados; as duas últimas, para encerrados.
public enum SituacaoDoSla
{
    DentroDoPrazo,
    VenceEmBreve,
    Atrasado,
    CumpridoNoPrazo,
    CumpridoComAtraso
}
