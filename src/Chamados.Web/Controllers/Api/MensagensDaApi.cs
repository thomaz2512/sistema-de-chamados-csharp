namespace Chamados.Web.Controllers.Api;

// Mensagens que só existem na API (as mensagens das regras ficam em Chamados.Dominio.Mensagens).
// Ficam juntas aqui para revisar ou traduzir num lugar só.
public static class MensagensDaApi
{
    public const string ChamadoNaoEncontrado = "Chamado não encontrado.";
    public const string SolicitanteNaoEncontrado = "Solicitante não encontrado.";
    public const string SolicitanteInexistente = "Não existe solicitante com o Id informado.";
    public const string SolicitanteTemChamados = "Este solicitante tem chamados e não pode ser excluído.";
    public const string PrioridadeObrigatoria = "A prioridade é obrigatória (Baixa, Media ou Alta).";
    public const string PrioridadeInvalida = "Prioridade inválida. Use Baixa, Media ou Alta.";
    public const string SituacaoInvalida = "Situação inválida. Use Aberto, EmAndamento ou Encerrado.";
    public const string ErroInesperado = "Ocorreu um erro inesperado. Tente de novo mais tarde.";
    public const string TituloMuitoLongo = "O título pode ter no máximo 100 caracteres.";
    public const string DescricaoMuitoLonga = "A descrição pode ter no máximo 2000 caracteres.";
    public const string NomeMuitoLongo = "O nome pode ter no máximo 100 caracteres.";
    public const string SetorMuitoLongo = "O setor pode ter no máximo 100 caracteres.";
    public const string AnalistaNaoEncontrado = "Analista não encontrado.";
    public const string AnalistaInexistente = "Não existe analista com o Id informado.";
    public const string ProjetoNaoEncontrado = "Projeto não encontrado.";
    public const string ProjetoInexistente = "Não existe projeto com o Id informado.";
    public const string EquipeMuitoLonga = "A equipe pode ter no máximo 100 caracteres.";
    public const string DescricaoDoProjetoMuitoLonga = "A descrição do projeto pode ter no máximo 500 caracteres.";
}
