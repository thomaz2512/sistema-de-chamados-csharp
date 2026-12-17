using System.ComponentModel.DataAnnotations;
using Chamados.Dominio;

namespace Chamados.Web.ViewModels;

// Formulário de novo projeto. Todo projeto nasce ativo (regra do domínio, em Projeto).
public class ProjetoFormulario
{
    [Display(Name = "Nome")]
    [Required(ErrorMessage = Mensagens.NomeDoProjetoObrigatorio)]
    [StringLength(Limites.TamanhoMaximoDoNome, ErrorMessage = TextosDaTela.TextoMuitoLongo)]
    public string? Nome { get; set; }

    [Display(Name = "Descrição")]
    [StringLength(Limites.TamanhoMaximoDaDescricaoDoProjeto, ErrorMessage = TextosDaTela.TextoMuitoLongo)]
    public string? Descricao { get; set; }
}
