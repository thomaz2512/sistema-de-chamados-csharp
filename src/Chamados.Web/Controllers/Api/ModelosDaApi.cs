using System.ComponentModel.DataAnnotations;
using Chamados.Dominio;

namespace Chamados.Web.Controllers.Api;

// DTOs (Data Transfer Objects): classes simples só para entrada e saída de JSON.
// Por que não devolver o Chamado direto?
// 1) Chamado aponta para Solicitante, que tem a lista de Chamados, que aponta de volta...
//    o JSON entraria em ciclo. 2) Escolhemos exatamente o que o cliente pode enviar e ver.
// Lembra o $request->validate([...]) do Laravel: as regras ficam nos atributos [Required] etc.,
// e o [ApiController] responde 400 sozinho se alguma falhar, antes de chegar na action.


// Corpo do POST api/chamados.
public class NovoChamadoEntrada
{
    [Required(ErrorMessage = Mensagens.TituloObrigatorio)]
    [StringLength(Limites.TamanhoMaximoDoTitulo, ErrorMessage = MensagensDaApi.TituloMuitoLongo)]
    public string? Titulo { get; set; }

    [StringLength(Limites.TamanhoMaximoDaDescricao, ErrorMessage = MensagensDaApi.DescricaoMuitoLonga)]
    public string? Descricao { get; set; }

    // A prioridade chega como texto ("Alta"). Se fosse do tipo Prioridade, um valor como "Urgente"
    // quebraria a leitura do JSON e o cliente receberia uma mensagem técnica em inglês.
    // Como texto, o [NomeDoEnum] confere se é Baixa, Media ou Alta (sem diferenciar maiúsculas)
    // e devolve 400 em português.
    // [Required]: se o campo não vier no JSON, dá 400 em vez de virar Baixa sem aviso.
    [Required(ErrorMessage = MensagensDaApi.PrioridadeObrigatoria)]
    [NomeDoEnum<Prioridade>(ErrorMessage = MensagensDaApi.PrioridadeInvalida)]
    public string? Prioridade { get; set; }

    // Só é chamado depois da validação, quando o texto já é uma prioridade válida.
    public Prioridade PrioridadeEscolhida() => Enum.Parse<Dominio.Prioridade>(Prioridade!, ignoreCase: true);

    // Se não vier no JSON, fica 0 e o [Range] devolve 400.
    [Range(1, int.MaxValue, ErrorMessage = Mensagens.SolicitanteObrigatorio)]
    public int SolicitanteId { get; set; }

    // Opcional: null (ou ausente no JSON) = sem projeto. Se vier, o controller confere se existe.
    [Range(1, int.MaxValue, ErrorMessage = Mensagens.ProjetoInvalido)]
    public int? ProjetoId { get; set; }
}

// Corpo do PUT api/chamados/{id}. O solicitante não muda depois de aberto.
public class EdicaoDeChamadoEntrada
{
    [Required(ErrorMessage = Mensagens.TituloObrigatorio)]
    [StringLength(Limites.TamanhoMaximoDoTitulo, ErrorMessage = MensagensDaApi.TituloMuitoLongo)]
    public string? Titulo { get; set; }

    [StringLength(Limites.TamanhoMaximoDaDescricao, ErrorMessage = MensagensDaApi.DescricaoMuitoLonga)]
    public string? Descricao { get; set; }

    // Texto pelo mesmo motivo explicado em NovoChamadoEntrada.
    [Required(ErrorMessage = MensagensDaApi.PrioridadeObrigatoria)]
    [NomeDoEnum<Prioridade>(ErrorMessage = MensagensDaApi.PrioridadeInvalida)]
    public string? Prioridade { get; set; }

    public Prioridade PrioridadeEscolhida() => Enum.Parse<Dominio.Prioridade>(Prioridade!, ignoreCase: true);

    // PUT troca o chamado inteiro: sem projetoId, o chamado sai do projeto.
    [Range(1, int.MaxValue, ErrorMessage = Mensagens.ProjetoInvalido)]
    public int? ProjetoId { get; set; }
}

// Corpo do POST api/chamados/{id}/iniciar-atendimento: quem vai atender.
public class InicioDeAtendimentoEntrada
{
    [Range(1, int.MaxValue, ErrorMessage = Mensagens.AnalistaObrigatorio)]
    public int AnalistaId { get; set; }
}

// Corpo do POST api/chamados/{id}/encerrar: o que foi feito para resolver.
// [Required] também recusa texto só com espaços. As regras de tamanho são conferidas
// de novo no domínio (Chamado.Encerrar), que é a fonte da verdade.
public class EncerramentoEntrada
{
    [Required(ErrorMessage = Mensagens.SolucaoObrigatoria)]
    [MinLength(Limites.TamanhoMinimoDaSolucao, ErrorMessage = Mensagens.SolucaoMuitoCurta)]
    [MaxLength(Limites.TamanhoMaximoDaSolucao, ErrorMessage = Mensagens.SolucaoMuitoLonga)]
    public string? Solucao { get; set; }

    // Quem encerrou. Se não vier no JSON, fica 0 e o [Range] devolve 400.
    [Range(1, int.MaxValue, ErrorMessage = Mensagens.AnalistaObrigatorio)]
    public int AnalistaId { get; set; }
}

// Corpo do POST api/analistas.
public class AnalistaEntrada
{
    [Required(ErrorMessage = Mensagens.NomeDoAnalistaObrigatorio)]
    [StringLength(Limites.TamanhoMaximoDoNome, ErrorMessage = MensagensDaApi.NomeMuitoLongo)]
    public string? Nome { get; set; }

    [StringLength(Limites.TamanhoMaximoDaEquipe, ErrorMessage = MensagensDaApi.EquipeMuitoLonga)]
    public string? Equipe { get; set; }
}

// Corpo do POST api/projetos.
public class ProjetoEntrada
{
    [Required(ErrorMessage = Mensagens.NomeDoProjetoObrigatorio)]
    [StringLength(Limites.TamanhoMaximoDoNome, ErrorMessage = MensagensDaApi.NomeMuitoLongo)]
    public string? Nome { get; set; }

    [StringLength(Limites.TamanhoMaximoDaDescricaoDoProjeto, ErrorMessage = MensagensDaApi.DescricaoDoProjetoMuitoLonga)]
    public string? Descricao { get; set; }
}

// Corpo do POST e do PUT de api/solicitantes.
public class SolicitanteEntrada
{
    [Required(ErrorMessage = Mensagens.NomeDoSolicitanteObrigatorio)]
    [StringLength(Limites.TamanhoMaximoDoNome, ErrorMessage = MensagensDaApi.NomeMuitoLongo)]
    public string? Nome { get; set; }

    [StringLength(Limites.TamanhoMaximoDoSetor, ErrorMessage = MensagensDaApi.SetorMuitoLongo)]
    public string? Setor { get; set; }
}

// Saídas: "record" é uma forma curta de declarar uma classe só com dados.
public record ChamadoResposta(
    int Id,
    string Titulo,
    string? Descricao,
    Prioridade Prioridade,
    Situacao Situacao,
    DateTime DataAbertura,
    DateTime? DataEncerramento,
    string? Solucao,
    int SolicitanteId,
    int? AnalistaId,
    string? NomeDoAnalista,
    int? ProjetoId,
    string? NomeDoProjeto,
    DateTime PrazoSla,
    SituacaoDoSla SituacaoSla)
{
    // Os nomes de analista e projeto só aparecem se o controller trouxe os dois junto (Include).
    // A situação do SLA é calculada na hora da resposta (DateTime.Now).
    public static ChamadoResposta De(Chamado chamado) => new(
        chamado.Id,
        chamado.Titulo,
        chamado.Descricao,
        chamado.Prioridade,
        chamado.Situacao,
        chamado.DataAbertura,
        chamado.DataEncerramento,
        chamado.Solucao,
        chamado.SolicitanteId,
        chamado.AnalistaId,
        chamado.Analista?.Nome,
        chamado.ProjetoId,
        chamado.Projeto?.Nome,
        chamado.PrazoSla,
        chamado.SituacaoSla(DateTime.Now));
}

public record AnalistaResposta(int Id, string Nome, string? Equipe)
{
    public static AnalistaResposta De(Analista analista) => new(analista.Id, analista.Nome, analista.Equipe);
}

public record ProjetoResposta(int Id, string Nome, string? Descricao, bool Ativo)
{
    public static ProjetoResposta De(Projeto projeto) => new(projeto.Id, projeto.Nome, projeto.Descricao, projeto.Ativo);
}

public record SolicitanteResposta(int Id, string Nome, string Setor)
{
    public static SolicitanteResposta De(Solicitante solicitante) =>
        new(solicitante.Id, solicitante.Nome, solicitante.Setor);
}
