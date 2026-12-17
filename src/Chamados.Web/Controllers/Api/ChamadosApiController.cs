using Chamados.Dominio;
using Chamados.Web.Dados;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.EntityFrameworkCore;

namespace Chamados.Web.Controllers.Api;

// HTTP em uma frase: o cliente manda um pedido (verbo + endereço + corpo opcional)
// e o servidor devolve uma resposta (código de status + corpo, aqui em JSON).
//
// [ApiController]: liga comportamentos de API, como responder 400 sozinho quando a validação
// dos DTOs falha e ler o corpo JSON automaticamente.
// [Route("api/chamados")]: endereço base de todas as actions desta classe.
// No Laravel seria parecido com Route::apiResource('chamados', ...) em routes/api.php,
// só que aqui a rota fica escrita em cima do próprio controller.
//
// O nome ChamadosApiController evita conflito com o ChamadosController das telas (etapa 4).
//
// async/await: enquanto espera o banco responder, a thread fica livre para atender
// outra requisição. Por isso os métodos do EF terminam em "Async" e as actions devolvem Task.
[ApiController]
[Route("api/chamados")]
public class ChamadosApiController : ControllerBase
{
    private readonly AppDbContext _banco;

    // Injeção de dependência: o ASP.NET Core entrega um AppDbContext novo a cada requisição.
    public ChamadosApiController(AppDbContext banco)
    {
        _banco = banco;
    }

    // GET api/chamados -> 200 OK com a lista. GET só lê, nunca altera dados.
    [HttpGet]
    public async Task<ActionResult<List<ChamadoResposta>>> Listar()
    {
        var chamados = await ComAnalistaEProjeto().OrderBy(c => c.Id).ToListAsync();
        return chamados.Select(ChamadoResposta.De).ToList();
    }

    // GET api/chamados/por-situacao/Aberto -> 200 com os chamados daquela situação.
    // Exemplo de SQL puro com parâmetro: veja AppDbContext.ChamadosPorSituacao.
    // O texto da rota é conferido antes (Aberto, EmAndamento ou Encerrado); se não for válido, 400.
    [HttpGet("por-situacao/{situacao}")]
    public async Task<ActionResult<List<ChamadoResposta>>> ListarPorSituacao(string situacao)
    {
        // LeitorDeEnum: aceita o nome sem diferenciar maiúsculas e recusa números ("7").
        // É a mesma regra da prioridade nos DTOs.
        if (!LeitorDeEnum.TentarLer<Situacao>(situacao, out var situacaoEscolhida))
        {
            return Erro(MensagensDaApi.SituacaoInvalida, StatusCodes.Status400BadRequest);
        }

        // Include também funciona depois do FromSql: o EF monta o JOIN em volta do SQL escrito à mão.
        var chamados = await _banco.ChamadosPorSituacao(situacaoEscolhida.ToString())
            .Include(c => c.Analista)
            .Include(c => c.Projeto)
            .OrderBy(c => c.Id)
            .ToListAsync();
        return chamados.Select(ChamadoResposta.De).ToList();
    }

    // GET api/chamados/5 -> 200 com o chamado, ou 404 Not Found se o Id não existe.
    // "{id:int}" só aceita número: "api/chamados/abc" nem chega aqui.
    [HttpGet("{id:int}")]
    public async Task<ActionResult<ChamadoResposta>> BuscarPorId(int id)
    {
        // Procura pela chave primária (SELECT ... WHERE Id = @id), com analista e projeto.
        var chamado = await BuscarCompleto(id);
        if (chamado is null)
        {
            return Erro(MensagensDaApi.ChamadoNaoEncontrado, StatusCodes.Status404NotFound);
        }

        return ChamadoResposta.De(chamado);
    }

    // POST api/chamados -> cria um recurso novo.
    // 201 Created + cabeçalho Location com o endereço do novo chamado (CreatedAtAction monta isso).
    // 400 Bad Request se os dados forem inválidos.
    [HttpPost]
    public async Task<ActionResult<ChamadoResposta>> Criar(NovoChamadoEntrada entrada)
    {
        // Os dados passaram pelo [Required] etc., mas o Id do solicitante pode não existir.
        if (!await _banco.Solicitantes.AnyAsync(s => s.Id == entrada.SolicitanteId))
        {
            return Erro(MensagensDaApi.SolicitanteInexistente, StatusCodes.Status400BadRequest);
        }

        if (!await ProjetoExiste(entrada.ProjetoId))
        {
            return Erro(MensagensDaApi.ProjetoInexistente, StatusCodes.Status400BadRequest);
        }

        try
        {
            var chamado = new Chamado(entrada.Titulo!, entrada.Descricao, entrada.PrioridadeEscolhida(),
                entrada.SolicitanteId, entrada.ProjetoId);
            _banco.Chamados.Add(chamado);
            // SaveChanges faz o INSERT; o banco gera o Id e o EF o coloca em chamado.Id.
            await _banco.SaveChangesAsync();
            await CarregarAnalistaEProjeto(chamado);
            return CreatedAtAction(nameof(BuscarPorId), new { id = chamado.Id }, ChamadoResposta.De(chamado));
        }
        catch (RegraDeNegocioException ex)
        {
            // Na criação, a regra quebrada só pode ser dado inválido (título ou solicitante) -> 400.
            return Erro(ex.Message, StatusCodes.Status400BadRequest);
        }
    }

    // PUT api/chamados/5 -> altera um recurso existente e devolve 200 com ele atualizado.
    // 409 Conflict: o pedido é válido, mas conflita com o estado atual (chamado encerrado).
    [HttpPut("{id:int}")]
    public async Task<ActionResult<ChamadoResposta>> Editar(int id, EdicaoDeChamadoEntrada entrada)
    {
        var chamado = await _banco.Chamados.FindAsync(id);
        if (chamado is null)
        {
            return Erro(MensagensDaApi.ChamadoNaoEncontrado, StatusCodes.Status404NotFound);
        }

        if (!await ProjetoExiste(entrada.ProjetoId))
        {
            return Erro(MensagensDaApi.ProjetoInexistente, StatusCodes.Status400BadRequest);
        }

        try
        {
            chamado.Editar(entrada.Titulo!, entrada.Descricao, entrada.PrioridadeEscolhida(), entrada.ProjetoId);
            // O EF percebeu o que mudou no objeto e faz só o UPDATE necessário.
            await _banco.SaveChangesAsync();
            await CarregarAnalistaEProjeto(chamado);
            return ChamadoResposta.De(chamado);
        }
        catch (RegraDeNegocioException ex)
        {
            // O domínio confere "encerrado" antes do título. Se o chamado está encerrado,
            // é conflito de estado (409); senão, foi dado inválido (400).
            var status = chamado.EstaEncerrado ? StatusCodes.Status409Conflict : StatusCodes.Status400BadRequest;
            return Erro(ex.Message, status);
        }
    }

    // POST api/chamados/5/encerrar -> uma ação sobre o chamado, por isso POST e não PUT.
    // Corpo JSON obrigatório: { "solucao": "o que foi feito", "analistaId": 1 }.
    // 200 com o chamado encerrado (e a solução), 400 se a solução faltar ou for curta,
    // ou se o analista faltar ou não existir, 404 se não existe, 409 se já estava encerrado.
    // EmptyBodyBehavior.Allow: sem corpo, "entrada" chega null em vez de o ASP.NET Core
    // responder sozinho com mensagens em inglês. Aí devolvemos o 400 em português.
    [HttpPost("{id:int}/encerrar")]
    public async Task<ActionResult<ChamadoResposta>> Encerrar(
        int id, [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] EncerramentoEntrada? entrada)
    {
        if (entrada is null)
        {
            return Erro(Mensagens.SolucaoObrigatoria, StatusCodes.Status400BadRequest);
        }

        var chamado = await _banco.Chamados.FindAsync(id);
        if (chamado is null)
        {
            return Erro(MensagensDaApi.ChamadoNaoEncontrado, StatusCodes.Status404NotFound);
        }

        // Analista que não existe: 400 com mensagem clara, em vez do erro da chave estrangeira (500).
        // Se o chamado já está encerrado, deixa o domínio responder 409 (o estado é o problema maior).
        if (!chamado.EstaEncerrado && !await _banco.Analistas.AnyAsync(a => a.Id == entrada.AnalistaId))
        {
            return Erro(MensagensDaApi.AnalistaInexistente, StatusCodes.Status400BadRequest);
        }

        try
        {
            chamado.Encerrar(entrada.Solucao!, entrada.AnalistaId);
            await _banco.SaveChangesAsync();
            await CarregarAnalistaEProjeto(chamado);
            return ChamadoResposta.De(chamado);
        }
        catch (RegraDeNegocioException ex)
        {
            // Mesma ideia do Editar: o domínio confere "já encerrado" antes da solução.
            // Já encerrado é conflito de estado (409); senão, a solução era inválida (400).
            // Ex.: "   ok        " passa no [MinLength] do DTO (conta os espaços),
            // mas o domínio faz Trim e recusa.
            var status = chamado.EstaEncerrado ? StatusCodes.Status409Conflict : StatusCodes.Status400BadRequest;
            return Erro(ex.Message, status);
        }
    }

    // POST api/chamados/5/iniciar-atendimento -> Aberto vira EmAndamento.
    // Corpo JSON obrigatório: { "analistaId": 1 } (quem vai atender).
    // 400 se o analista faltar ou não existir, 404 se o chamado não existe,
    // 409 se já estiver em andamento ou encerrado.
    [HttpPost("{id:int}/iniciar-atendimento")]
    public async Task<ActionResult<ChamadoResposta>> IniciarAtendimento(
        int id, [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] InicioDeAtendimentoEntrada? entrada)
    {
        if (entrada is null)
        {
            return Erro(Mensagens.AnalistaObrigatorio, StatusCodes.Status400BadRequest);
        }

        var chamado = await _banco.Chamados.FindAsync(id);
        if (chamado is null)
        {
            return Erro(MensagensDaApi.ChamadoNaoEncontrado, StatusCodes.Status404NotFound);
        }

        // Só confere o analista se o chamado ainda está Aberto; senão o domínio responde 409.
        if (chamado.Situacao == Situacao.Aberto && !await _banco.Analistas.AnyAsync(a => a.Id == entrada.AnalistaId))
        {
            return Erro(MensagensDaApi.AnalistaInexistente, StatusCodes.Status400BadRequest);
        }

        try
        {
            chamado.IniciarAtendimento(entrada.AnalistaId);
            await _banco.SaveChangesAsync();
            await CarregarAnalistaEProjeto(chamado);
            return ChamadoResposta.De(chamado);
        }
        catch (RegraDeNegocioException ex)
        {
            return Erro(ex.Message, StatusCodes.Status409Conflict);
        }
    }

    // DELETE api/chamados/5 -> 204 No Content: deu certo e não há nada para devolver
    // (o chamado não existe mais). 404 se o Id não existe.
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Excluir(int id)
    {
        var chamado = await _banco.Chamados.FindAsync(id);
        if (chamado is null)
        {
            return Erro(MensagensDaApi.ChamadoNaoEncontrado, StatusCodes.Status404NotFound);
        }

        _banco.Chamados.Remove(chamado);
        await _banco.SaveChangesAsync();
        return NoContent();
    }

    // Chamados com o analista e o projeto juntos (Include vira LEFT JOIN, porque as duas chaves aceitam NULL).
    private IQueryable<Chamado> ComAnalistaEProjeto()
    {
        return _banco.Chamados.Include(c => c.Analista).Include(c => c.Projeto);
    }

    private Task<Chamado?> BuscarCompleto(int id)
    {
        return ComAnalistaEProjeto().FirstOrDefaultAsync(c => c.Id == id);
    }

    // Depois de gravar, busca o analista e o projeto ligados (para a resposta trazer os nomes).
    private async Task CarregarAnalistaEProjeto(Chamado chamado)
    {
        await _banco.Entry(chamado).Reference(c => c.Analista).LoadAsync();
        await _banco.Entry(chamado).Reference(c => c.Projeto).LoadAsync();
    }

    // Sem projeto (null) é válido; com projeto, ele precisa existir.
    private async Task<bool> ProjetoExiste(int? projetoId)
    {
        return projetoId is null || await _banco.Projetos.AnyAsync(p => p.Id == projetoId);
    }

    // Problem() devolve um JSON padrão de erro (ProblemDetails, RFC 9457)
    // com "status" e "detail", sem expor detalhes internos como stack trace.
    private ObjectResult Erro(string mensagem, int status)
    {
        return Problem(detail: mensagem, statusCode: status);
    }
}
