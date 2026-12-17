using Chamados.Dominio;
using Chamados.Web.Dados;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Chamados.Web.Controllers.Api;

// Rotas de analistas: mesmo padrão do SolicitantesApiController (listar, buscar e criar).
[ApiController]
[Route("api/analistas")]
public class AnalistasApiController : ControllerBase
{
    private readonly AppDbContext _banco;

    public AnalistasApiController(AppDbContext banco)
    {
        _banco = banco;
    }

    // GET api/analistas -> 200 com a lista.
    [HttpGet]
    public async Task<ActionResult<List<AnalistaResposta>>> Listar()
    {
        var analistas = await _banco.Analistas.OrderBy(a => a.Id).ToListAsync();
        return analistas.Select(AnalistaResposta.De).ToList();
    }

    // GET api/analistas/1 -> 200 ou 404.
    [HttpGet("{id:int}")]
    public async Task<ActionResult<AnalistaResposta>> BuscarPorId(int id)
    {
        var analista = await _banco.Analistas.FindAsync(id);
        if (analista is null)
        {
            return Problem(detail: MensagensDaApi.AnalistaNaoEncontrado, statusCode: StatusCodes.Status404NotFound);
        }

        return AnalistaResposta.De(analista);
    }

    // POST api/analistas -> 201 com Location, ou 400 se o nome faltar.
    [HttpPost]
    public async Task<ActionResult<AnalistaResposta>> Criar(AnalistaEntrada entrada)
    {
        try
        {
            var analista = new Analista(entrada.Nome!, entrada.Equipe);
            _banco.Analistas.Add(analista);
            await _banco.SaveChangesAsync();
            return CreatedAtAction(nameof(BuscarPorId), new { id = analista.Id }, AnalistaResposta.De(analista));
        }
        catch (RegraDeNegocioException ex)
        {
            return Problem(detail: ex.Message, statusCode: StatusCodes.Status400BadRequest);
        }
    }
}
