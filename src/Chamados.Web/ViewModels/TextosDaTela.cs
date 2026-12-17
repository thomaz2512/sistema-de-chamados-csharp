using Chamados.Dominio;

namespace Chamados.Web.ViewModels;

// Todo texto que aparece nas telas e não é regra do domínio fica aqui, num lugar só.
// As mensagens das regras continuam em Chamados.Dominio.Mensagens.
public static class TextosDaTela
{
    public const string ChamadoCriado = "Chamado criado com sucesso.";
    public const string ChamadoAlterado = "Chamado alterado com sucesso.";
    public const string ChamadoEncerrado = "Chamado encerrado com sucesso.";
    public const string AtendimentoIniciado = "Atendimento iniciado.";
    public const string PrioridadeObrigatoria = "Escolha a prioridade.";
    public const string PrioridadeInvalida = "Prioridade inválida. Escolha Baixa, Média ou Alta.";
    public const string SituacaoInvalida = "Situação inválida no filtro. Mostrando todos os chamados.";
    public const string SolicitanteInexistente = "Escolha um solicitante da lista.";
    public const string AnalistaInexistente = "Escolha um analista da lista.";
    public const string ProjetoInexistente = "Escolha um projeto da lista ou \"Nenhum\".";
    public const string AnalistaCriado = "Analista cadastrado com sucesso.";
    public const string ProjetoCriado = "Projeto cadastrado com sucesso.";
    public const string ProjetoConcluido = "Projeto marcado como concluído.";
    public const string ProjetoReativado = "Projeto reativado.";
    public const string SemAnalista = "Sem analista registrado";
    public const string SemProjeto = "Nenhum";
    public const string SemEquipe = "-";
    public const string ProjetoAtivo = "Ativo";
    public const string ProjetoEncerrado = "Concluído";
    // Chamados encerrados antes de existir o campo Solução ficaram com ela vazia (NULL) no banco.
    public const string EncerradoSemSolucao = "Encerrado sem registro de solução (antes desta versão).";

    // Mensagens do model binding (quando o texto enviado nem vira número/enum, ex.: SolicitanteId=abc).
    // O padrão do ASP.NET Core é em inglês; o Program.cs troca por estas.
    public const string ValorInvalido = "O valor '{0}' não é válido para {1}.";
    public const string ValorObrigatorio = "O campo {0} é obrigatório.";
    public const string ValorInvalidoSemCampo = "O valor '{0}' não é válido.";
    public const string CampoInvalido = "O valor informado não é válido para {0}.";
    public const string CampoInvalidoSemNome = "O valor informado não é válido.";
    public const string CampoDeveSerNumero = "O campo {0} deve ser um número.";
    public const string CampoSemNomeDeveSerNumero = "O campo deve ser um número.";

    // {1} é trocado pelo número máximo do [StringLength] (vem de Limites).
    public const string TextoMuitoLongo = "O campo {0} pode ter no máximo {1} caracteres.";

    // O enum usa nomes sem acento e sem espaço ("Media", "EmAndamento");
    // na tela mostramos o texto amigável.
    public static string Nome(Prioridade prioridade) => prioridade switch
    {
        Prioridade.Baixa => "Baixa",
        Prioridade.Media => "Média",
        Prioridade.Alta => "Alta",
        _ => prioridade.ToString()
    };

    public static string Nome(Situacao situacao) => situacao switch
    {
        Situacao.Aberto => "Aberto",
        Situacao.EmAndamento => "Em andamento",
        Situacao.Encerrado => "Encerrado",
        _ => situacao.ToString()
    };

    // Texto do tempo em aberto (melhoria do chamado docs/chamados/02).
    // Ex.: "Aberto há 3 dias", "Aberto há 1 dia", "Resolvido em 0 dias".
    public static string TempoEmAberto(int dias, bool estaEncerrado)
    {
        var quantidade = Dias(dias);
        return estaEncerrado ? $"Resolvido em {quantidade}" : $"Aberto há {quantidade}";
    }

    // Usado pelas views: a conta fica no domínio (Chamado.DiasEmAberto), aqui só o texto.
    public static string TempoEmAberto(Chamado chamado, DateTime hoje) =>
        TempoEmAberto(chamado.DiasEmAberto(hoje), chamado.EstaEncerrado);

    public static string Nome(SituacaoDoSla situacao) => situacao switch
    {
        SituacaoDoSla.DentroDoPrazo => "Dentro do prazo",
        SituacaoDoSla.VenceEmBreve => "Vence em breve",
        SituacaoDoSla.Atrasado => "Atrasado",
        SituacaoDoSla.CumpridoNoPrazo => "Cumprido no prazo",
        SituacaoDoSla.CumpridoComAtraso => "Cumprido com atraso",
        _ => situacao.ToString()
    };

    // "1 dia" / "3 dias": usado no prazo do SLA.
    public static string Dias(int dias) => dias == 1 ? "1 dia" : $"{dias} dias";

    // Número com 1 casa decimal no formato brasileiro (2,5). Usado no painel.
    public static string Decimal(double valor) => valor.ToString("0.0", Cultura);

    // Porcentagem sem casas (87%). Sem base (0 encerrados), mostra "-" em vez de dividir por zero.
    public static string Porcentagem(int parte, int total) =>
        total == 0 ? "-" : $"{Math.Round(100.0 * parte / total)}%";

    private static readonly System.Globalization.CultureInfo Cultura = new("pt-BR");

    // Formato brasileiro de data e hora, usado em todas as telas.
    public static string Data(DateTime? data) => data?.ToString("dd/MM/yyyy HH:mm") ?? "-";
}
