using Chamados.Dominio;
using Chamados.Web.Dados;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Chamados.Web.Controllers.Api;

// Rotas de projetos: mesmo padrão do AnalistasApiController (listar, buscar e criar).
[ApiController]
[Route("api/projetos")]
public class ProjetosApiController : ControllerBase
{
    private readonly AppDbContext _banco;

    public ProjetosApiController(AppDbContext banco)
    {
        _banco = banco;
    }

    // GET api/projetos -> 200 com a lista.
    [HttpGet]
    public async Task<ActionResult<List<ProjetoResposta>>> Listar()
    {
        var projetos = await _banco.Projetos.OrderBy(p => p.Id).ToListAsync();
        return projetos.Select(ProjetoResposta.De).ToList();
    }

    // GET api/projetos/1 -> 200 ou 404.
    [HttpGet("{id:int}")]
    public async Task<ActionResult<ProjetoResposta>> BuscarPorId(int id)
    {
        var projeto = await _banco.Projetos.FindAsync(id);
        if (projeto is null)
        {
            return Problem(detail: MensagensDaApi.ProjetoNaoEncontrado, statusCode: StatusCodes.Status404NotFound);
        }

        return ProjetoResposta.De(projeto);
    }

    // POST api/projetos -> 201 com Location, ou 400 se o nome faltar.
    [HttpPost]
    public async Task<ActionResult<ProjetoResposta>> Criar(ProjetoEntrada entrada)
    {
        try
        {
            var projeto = new Projeto(entrada.Nome!, entrada.Descricao);
            _banco.Projetos.Add(projeto);
            await _banco.SaveChangesAsync();
            return CreatedAtAction(nameof(BuscarPorId), new { id = projeto.Id }, ProjetoResposta.De(projeto));
        }
        catch (RegraDeNegocioException ex)
        {
            return Problem(detail: ex.Message, statusCode: StatusCodes.Status400BadRequest);
        }
    }
}
