using Chamados.Dominio;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Chamados.Web.ViewModels;

// Dados da tela de lista: os chamados já filtrados e o filtro escolhido.
public class ListaDeChamados
{
    public List<Chamado> Chamados { get; set; } = new();

    // null = sem filtro (todas as situações).
    public Situacao? SituacaoEscolhida { get; set; }

    // Filtro opcional por projeto (null = todos). As opções vêm do banco (controller).
    public int? ProjetoEscolhido { get; set; }
    public List<SelectListItem> Projetos { get; set; } = new();

    // Momento usado para calcular o SLA de todas as linhas (o mesmo para a página inteira).
    public DateTime Agora { get; set; }

    // Opções do filtro, montadas a partir do enum Situacao (inclui EmAndamento).
    public List<SelectListItem> Situacoes => Enum.GetValues<Situacao>()
        .Select(s => new SelectListItem(TextosDaTela.Nome(s), s.ToString(), s == SituacaoEscolhida))
        .ToList();
}
