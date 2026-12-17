using Chamados.Dominio;
using Chamados.Web.Dados;
using Chamados.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Chamados.Web.Controllers;

// Telas de analistas: listar e cadastrar. Mesmo caminho do ChamadosController
// (validação do ViewModel, regra no domínio, PRG com mensagem no TempData).
public class AnalistasController : Controller
{
    private readonly AppDbContext _banco;

    public AnalistasController(AppDbContext banco)
    {
        _banco = banco;
    }

    // GET /Analistas
    public async Task<IActionResult> Index()
    {
        var analistas = await _banco.Analistas.OrderBy(a => a.Nome).ToListAsync();
        return View(analistas);
    }

    // GET /Analistas/Criar
    public IActionResult Criar()
    {
        return View(new AnalistaFormulario());
    }

    // POST /Analistas/Criar
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Criar(AnalistaFormulario formulario)
    {
        if (!ModelState.IsValid)
        {
            return View(formulario);
        }

        try
        {
            _banco.Analistas.Add(new Analista(formulario.Nome!, formulario.Equipe));
            await _banco.SaveChangesAsync();
            TempData[ChamadosController.ChaveSucesso] = TextosDaTela.AnalistaCriado;
            return RedirectToAction(nameof(Index));
        }
        catch (RegraDeNegocioException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return View(formulario);
        }
    }
}
