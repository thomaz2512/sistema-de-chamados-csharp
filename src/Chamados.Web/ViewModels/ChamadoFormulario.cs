using System.ComponentModel.DataAnnotations;
using Chamados.Dominio;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Chamados.Web.ViewModels;

// ViewModel x entidade:
// - A entidade (Chamado, no domínio) guarda as regras e vai para o banco.
//   As propriedades dela têm "private set": o formulário não consegue mexer direto nela.
// - O ViewModel é só o "molde do formulário": os campos que a tela mostra e recebe,
//   com as validações de tela ([Required], [StringLength]) e as listas dos <select>.
// No Laravel seria parecido com um FormRequest: valida o que veio do formulário
// antes de chegar no Model.
//
// O mesmo ViewModel serve para Criar e Editar. Na edição, o solicitante não muda
// (igual à API), então a tela só mostra o nome dele.
public class ChamadoFormulario
{
    // 0 na criação; o Id do chamado na edição.
    //
    // Overposting: o MVC preenche QUALQUER propriedade do ViewModel que tenha um campo
    // com o mesmo nome no formulário enviado, mesmo que a tela não mostre esse campo.
    // Quem monta o POST na mão poderia mandar "Id=2" e mexer em outro chamado.
    // [BindNever]: o MVC nunca lê este campo do que o usuário enviou. O Id vem só da URL
    // e o controller o preenche (CompletarParaMostrar). No Laravel, a ideia é parecida
    // com o $fillable / $guarded do Model.
    [BindNever]
    public int Id { get; set; }

    // [Display(Name)] é o texto do <label> gerado pelo asp-for e entra no {0} das mensagens.
    [Display(Name = "Título")]
    [Required(ErrorMessage = Mensagens.TituloObrigatorio)]
    [StringLength(Limites.TamanhoMaximoDoTitulo, ErrorMessage = TextosDaTela.TextoMuitoLongo)]
    public string? Titulo { get; set; }

    [Display(Name = "Descrição")]
    [StringLength(Limites.TamanhoMaximoDaDescricao, ErrorMessage = TextosDaTela.TextoMuitoLongo)]
    public string? Descricao { get; set; }

    // Texto ("Media"), como na API: o tipo enum aceitaria "2" num POST feito na mão e
    // gravaria Alta. O [NomeDoEnum] só aceita os nomes (mesma regra da API, via LeitorDeEnum).
    // Se nada for escolhido, o [Required] reclama, em vez de virar Baixa sem aviso.
    [Display(Name = "Prioridade")]
    [Required(ErrorMessage = TextosDaTela.PrioridadeObrigatoria)]
    [NomeDoEnum<Dominio.Prioridade>(ErrorMessage = TextosDaTela.PrioridadeInvalida)]
    public string? Prioridade { get; set; }

    // Só é chamado depois da validação, quando o texto já é uma prioridade válida.
    public Prioridade PrioridadeEscolhida() => Enum.Parse<Dominio.Prioridade>(Prioridade!, ignoreCase: true);

    // Só é obrigatório na criação; o controller ignora este campo na edição.
    [Display(Name = "Solicitante")]
    [Required(ErrorMessage = Mensagens.SolicitanteObrigatorio)]
    public int? SolicitanteId { get; set; }

    // Opcional: vazio = "Nenhum" projeto. O controller confere se o Id existe.
    [Display(Name = "Projeto")]
    public int? ProjetoId { get; set; }

    // Daqui para baixo: dados só para mostrar na tela. [ValidateNever] diz ao MVC
    // para não validar nem esperar esses campos no formulário enviado.
    [ValidateNever]
    public string NomeDoSolicitante { get; set; } = string.Empty;

    [ValidateNever]
    public bool EstaEncerrado { get; set; }

    [ValidateNever]
    public List<SelectListItem> Solicitantes { get; set; } = new();

    [ValidateNever]
    public List<SelectListItem> Projetos { get; set; } = new();

    // Opções do <select> de prioridade: o valor enviado é o nome do enum ("Media"),
    // o texto mostrado é o amigável ("Média"). A lista sai do próprio enum.
    [ValidateNever]
    public List<SelectListItem> Prioridades { get; } = Enum.GetValues<Dominio.Prioridade>()
        .Select(p => new SelectListItem(TextosDaTela.Nome(p), p.ToString()))
        .ToList();
}
