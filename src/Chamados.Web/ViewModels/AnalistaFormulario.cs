using System.ComponentModel.DataAnnotations;
using Chamados.Dominio;

namespace Chamados.Web.ViewModels;

// Formulário de novo analista. As regras são conferidas de novo no domínio (Analista).
public class AnalistaFormulario
{
    [Display(Name = "Nome")]
    [Required(ErrorMessage = Mensagens.NomeDoAnalistaObrigatorio)]
    [StringLength(Limites.TamanhoMaximoDoNome, ErrorMessage = TextosDaTela.TextoMuitoLongo)]
    public string? Nome { get; set; }

    [Display(Name = "Equipe")]
    [StringLength(Limites.TamanhoMaximoDaEquipe, ErrorMessage = TextosDaTela.TextoMuitoLongo)]
    public string? Equipe { get; set; }
}
