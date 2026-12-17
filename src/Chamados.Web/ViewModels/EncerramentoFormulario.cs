using System.ComponentModel.DataAnnotations;
using Chamados.Dominio;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Chamados.Web.ViewModels;

// Molde da tela de encerrar: o chamado (só para mostrar) e a solução digitada.
// A solução é obrigatória (pedido do João): encerrar sem explicar o que foi feito não vale.
// As mesmas regras são conferidas de novo no domínio (Chamado.Encerrar), a fonte da verdade.
public class EncerramentoFormulario
{
    // Só para mostrar título, etiquetas e o Id na tela. Vem sempre do banco, nunca do formulário:
    // [BindNever] impede que um POST montado na mão preencha este campo (overposting).
    // [ValidateNever]: não é campo do formulário, então não há o que validar.
    [BindNever]
    [ValidateNever]
    public Chamado Chamado { get; set; } = null!;

    [Display(Name = "O que foi feito para resolver?")]
    [Required(ErrorMessage = Mensagens.SolucaoObrigatoria)]
    [MinLength(Limites.TamanhoMinimoDaSolucao, ErrorMessage = Mensagens.SolucaoMuitoCurta)]
    [MaxLength(Limites.TamanhoMaximoDaSolucao, ErrorMessage = Mensagens.SolucaoMuitoLonga)]
    public string? Solucao { get; set; }

    // Quem encerrou (obrigatório). Vem escolhido com o analista atual, se houver.
    [Display(Name = "Analista que encerrou")]
    [Required(ErrorMessage = Mensagens.AnalistaObrigatorio)]
    public int? AnalistaId { get; set; }

    [ValidateNever]
    public List<SelectListItem> Analistas { get; set; } = new();
}
