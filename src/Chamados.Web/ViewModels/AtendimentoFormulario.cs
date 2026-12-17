using System.ComponentModel.DataAnnotations;
using Chamados.Dominio;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Chamados.Web.ViewModels;

// Molde da tela "Iniciar atendimento": escolher o analista que vai atender.
// Mesmo jeito do EncerramentoFormulario: o chamado vem do banco, só o analista vem do formulário.
public class AtendimentoFormulario
{
    [BindNever]
    [ValidateNever]
    public Chamado Chamado { get; set; } = null!;

    [Display(Name = "Analista responsável")]
    [Required(ErrorMessage = Mensagens.AnalistaObrigatorio)]
    public int? AnalistaId { get; set; }

    [ValidateNever]
    public List<SelectListItem> Analistas { get; set; } = new();
}
