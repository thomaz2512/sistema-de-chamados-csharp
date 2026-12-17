using Chamados.Dominio;
using Chamados.Web.Dados;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Chamados.Web.Controllers.Api;

// Rotas de solicitantes: mesmo padrão do ChamadosApiController.
[ApiController]
[Route("api/solicitantes")]
public class SolicitantesApiController : ControllerBase
{
    private readonly AppDbContext _banco;

    public SolicitantesApiController(AppDbContext banco)
    {
        _banco = banco;
    }

    // GET api/solicitantes -> 200 com a lista.
    [HttpGet]
    public async Task<ActionResult<List<SolicitanteResposta>>> Listar()
    {
        var solicitantes = await _banco.Solicitantes.OrderBy(s => s.Id).ToListAsync();
        return solicitantes.Select(SolicitanteResposta.De).ToList();
    }

    // GET api/solicitantes/1 -> 200 ou 404.
    [HttpGet("{id:int}")]
    public async Task<ActionResult<SolicitanteResposta>> BuscarPorId(int id)
    {
        var solicitante = await _banco.Solicitantes.FindAsync(id);
        if (solicitante is null)
        {
            return Erro(MensagensDaApi.SolicitanteNaoEncontrado, StatusCodes.Status404NotFound);
        }

        return SolicitanteResposta.De(solicitante);
    }

    // POST api/solicitantes -> 201 com Location, ou 400 se o nome faltar.
    [HttpPost]
    public async Task<ActionResult<SolicitanteResposta>> Criar(SolicitanteEntrada entrada)
    {
        try
        {
            var solicitante = new Solicitante(entrada.Nome!, entrada.Setor ?? string.Empty);
            _banco.Solicitantes.Add(solicitante);
            await _banco.SaveChangesAsync();
            return CreatedAtAction(nameof(BuscarPorId), new { id = solicitante.Id }, SolicitanteResposta.De(solicitante));
        }
        catch (RegraDeNegocioException ex)
        {
            return Erro(ex.Message, StatusCodes.Status400BadRequest);
        }
    }

    // PUT api/solicitantes/1 -> 200 com os dados novos, 400 ou 404.
    [HttpPut("{id:int}")]
    public async Task<ActionResult<SolicitanteResposta>> Editar(int id, SolicitanteEntrada entrada)
    {
        var solicitante = await _banco.Solicitantes.FindAsync(id);
        if (solicitante is null)
        {
            return Erro(MensagensDaApi.SolicitanteNaoEncontrado, StatusCodes.Status404NotFound);
        }

        try
        {
            solicitante.Alterar(entrada.Nome!, entrada.Setor ?? string.Empty);
            await _banco.SaveChangesAsync();
            return SolicitanteResposta.De(solicitante);
        }
        catch (RegraDeNegocioException ex)
        {
            return Erro(ex.Message, StatusCodes.Status400BadRequest);
        }
    }

    // DELETE api/solicitantes/1 -> 204, 404, ou 409 se ele ainda tem chamados
    // (apagar deixaria chamados apontando para um solicitante que não existe).
    // A chave estrangeira com OnDelete Restrict (AppDbContext) também impede isso no banco;
    // a conferência abaixo existe para responder 409 com uma mensagem clara, em vez de um erro 500.
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Excluir(int id)
    {
        var solicitante = await _banco.Solicitantes.FindAsync(id);
        if (solicitante is null)
        {
            return Erro(MensagensDaApi.SolicitanteNaoEncontrado, StatusCodes.Status404NotFound);
        }

        if (await _banco.Chamados.AnyAsync(c => c.SolicitanteId == id))
        {
            return Erro(MensagensDaApi.SolicitanteTemChamados, StatusCodes.Status409Conflict);
        }

        _banco.Solicitantes.Remove(solicitante);
        await _banco.SaveChangesAsync();
        return NoContent();
    }

    private ObjectResult Erro(string mensagem, int status)
    {
        return Problem(detail: mensagem, statusCode: status);
    }
}
