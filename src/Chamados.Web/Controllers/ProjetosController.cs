using Chamados.Dominio;
using Chamados.Web.Dados;
using Chamados.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Chamados.Web.Controllers;

// Telas de projetos: listar, cadastrar e marcar como concluído/reativar.
public class ProjetosController : Controller
{
    private readonly AppDbContext _banco;

    public ProjetosController(AppDbContext banco)
    {
        _banco = banco;
    }

    // GET /Projetos (ativos primeiro, depois por nome)
    public async Task<IActionResult> Index()
    {
        var projetos = await _banco.Projetos.OrderByDescending(p => p.Ativo).ThenBy(p => p.Nome).ToListAsync();
        return View(projetos);
    }

    // GET /Projetos/Criar
    public IActionResult Criar()
    {
        return View(new ProjetoFormulario());
    }

    // POST /Projetos/Criar
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Criar(ProjetoFormulario formulario)
    {
        if (!ModelState.IsValid)
        {
            return View(formulario);
        }

        try
        {
            _banco.Projetos.Add(new Projeto(formulario.Nome!, formulario.Descricao));
            await _banco.SaveChangesAsync();
            TempData[ChamadosController.ChaveSucesso] = TextosDaTela.ProjetoCriado;
            return RedirectToAction(nameof(Index));
        }
        catch (RegraDeNegocioException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return View(formulario);
        }
    }

    // POST /Projetos/DefinirAtivo/2 com ativo=false (concluir) ou ativo=true (reativar).
    // Projeto concluído some do <select> de novos chamados, mas continua no painel e na lista.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DefinirAtivo([FromRoute] int id, bool ativo)
    {
        var projeto = await _banco.Projetos.FindAsync(id);
        if (projeto is null)
        {
            return NotFound();
        }

        projeto.DefinirAtivo(ativo);
        await _banco.SaveChangesAsync();
        TempData[ChamadosController.ChaveSucesso] = ativo ? TextosDaTela.ProjetoReativado : TextosDaTela.ProjetoConcluido;
        return RedirectToAction(nameof(Index));
    }
}
