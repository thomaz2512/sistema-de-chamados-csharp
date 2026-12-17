using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Chamados.Dominio;
using Chamados.Web.Controllers.Api;

namespace Chamados.Testes;

// Testes de integração: sobem a aplicação inteira em memória (WebApplicationFactory)
// e fazem requisições HTTP de verdade nas rotas, passando por rota, validação e JSON.
// Cada teste cria os próprios dados, então a ordem dos testes não importa.
public class ApiChamadosTestes : IClassFixture<FabricaDeTestes>
{
    private const int SolicitanteDoSeed = 1;
    private const int IdInexistente = 99999;
    private const int AnalistaDoSeed = 1;

    private const string Solucao = "Reiniciei o receptor USB e troquei a pilha do mouse.";

    private readonly HttpClient _cliente;

    public ApiChamadosTestes(FabricaDeTestes fabrica)
    {
        _cliente = fabrica.CreateClient();
    }

    // POST api/chamados/{id}/encerrar com o corpo { "solucao": ..., "analistaId": ... }.
    private Task<HttpResponseMessage> Encerrar(int id, string? solucao = Solucao, int analistaId = AnalistaDoSeed) =>
        _cliente.PostAsJsonAsync($"/api/chamados/{id}/encerrar", new { solucao, analistaId });

    // POST api/chamados/{id}/iniciar-atendimento com o corpo { "analistaId": ... }.
    private Task<HttpResponseMessage> IniciarAtendimento(int id, int analistaId = AnalistaDoSeed) =>
        _cliente.PostAsJsonAsync($"/api/chamados/{id}/iniciar-atendimento", new { analistaId });

    private async Task<JsonElement> CriarChamado(string titulo = "Mouse sem fio parou")
    {
        var resposta = await _cliente.PostAsJsonAsync("/api/chamados", new
        {
            titulo,
            descricao = "Já troquei a pilha",
            prioridade = "Media",
            solicitanteId = SolicitanteDoSeed
        });
        Assert.Equal(HttpStatusCode.Created, resposta.StatusCode);
        return await resposta.Content.ReadFromJsonAsync<JsonElement>();
    }

    [Fact]
    public async Task Listar_Retorna200ComOsChamados()
    {
        var resposta = await _cliente.GetAsync("/api/chamados");

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        var lista = await resposta.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(lista.GetArrayLength() > 0);
    }

    [Fact]
    public async Task Criar_ComDadosValidos_Retorna201AbertoComLocation()
    {
        var resposta = await _cliente.PostAsJsonAsync("/api/chamados", new
        {
            titulo = "Teclado com tecla presa",
            prioridade = "Alta",
            solicitanteId = SolicitanteDoSeed
        });

        Assert.Equal(HttpStatusCode.Created, resposta.StatusCode);
        var corpo = await resposta.Content.ReadFromJsonAsync<JsonElement>();
        var id = corpo.GetProperty("id").GetInt32();
        Assert.Equal("Aberto", corpo.GetProperty("situacao").GetString());
        Assert.Equal("Alta", corpo.GetProperty("prioridade").GetString());
        Assert.EndsWith($"/api/chamados/{id}", resposta.Headers.Location!.ToString());
    }

    [Fact]
    public async Task Criar_SemTitulo_Retorna400ComMensagem()
    {
        var resposta = await _cliente.PostAsJsonAsync("/api/chamados", new
        {
            titulo = "  ",
            prioridade = "Baixa",
            solicitanteId = SolicitanteDoSeed
        });

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
        Assert.Contains(Mensagens.TituloObrigatorio, await resposta.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Criar_SemSolicitante_Retorna400ComMensagem()
    {
        var resposta = await _cliente.PostAsJsonAsync("/api/chamados", new
        {
            titulo = "Sem solicitante",
            prioridade = "Baixa"
        });

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
        Assert.Contains(Mensagens.SolicitanteObrigatorio, await resposta.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Criar_ComSolicitanteInexistente_Retorna400()
    {
        var resposta = await _cliente.PostAsJsonAsync("/api/chamados", new
        {
            titulo = "Solicitante fantasma",
            prioridade = "Baixa",
            solicitanteId = IdInexistente
        });

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
    }

    [Fact]
    public async Task BuscarPorId_Existente_Retorna200()
    {
        var criado = await CriarChamado();
        var id = criado.GetProperty("id").GetInt32();

        var resposta = await _cliente.GetAsync($"/api/chamados/{id}");

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        var corpo = await resposta.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(id, corpo.GetProperty("id").GetInt32());
    }

    [Fact]
    public async Task BuscarPorId_Inexistente_Retorna404()
    {
        var resposta = await _cliente.GetAsync($"/api/chamados/{IdInexistente}");

        Assert.Equal(HttpStatusCode.NotFound, resposta.StatusCode);
    }

    [Fact]
    public async Task Editar_ChamadoAberto_Retorna200ComDadosNovos()
    {
        var id = (await CriarChamado()).GetProperty("id").GetInt32();

        var resposta = await _cliente.PutAsJsonAsync($"/api/chamados/{id}", new
        {
            titulo = "Título corrigido",
            prioridade = "Alta"
        });

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        var corpo = await resposta.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Título corrigido", corpo.GetProperty("titulo").GetString());
    }

    [Fact]
    public async Task Encerrar_ChamadoAberto_Retorna200ComDataDeEncerramentoESolucao()
    {
        var id = (await CriarChamado()).GetProperty("id").GetInt32();

        var resposta = await Encerrar(id, "  " + Solucao + "  ");

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        var corpo = await resposta.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Encerrado", corpo.GetProperty("situacao").GetString());
        Assert.NotEqual(JsonValueKind.Null, corpo.GetProperty("dataEncerramento").ValueKind);
        Assert.Equal(Solucao, corpo.GetProperty("solucao").GetString());

        // A solução foi gravada no banco: aparece também no GET.
        var buscado = await _cliente.GetFromJsonAsync<JsonElement>($"/api/chamados/{id}");
        Assert.Equal(Solucao, buscado.GetProperty("solucao").GetString());
    }

    // Solução obrigatória: sem ela (ou curta demais), 400 e o chamado continua aberto.
    [Theory]
    [InlineData(null, Mensagens.SolucaoObrigatoria)]
    [InlineData("   ", Mensagens.SolucaoObrigatoria)]
    [InlineData("ok", Mensagens.SolucaoMuitoCurta)]
    [InlineData("   ok        ", Mensagens.SolucaoMuitoCurta)]
    public async Task Encerrar_SemSolucaoOuCurta_Retorna400ENaoEncerra(string? solucao, string mensagem)
    {
        var id = (await CriarChamado()).GetProperty("id").GetInt32();

        var resposta = await Encerrar(id, solucao);

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
        Assert.Contains(mensagem, await resposta.Content.ReadAsStringAsync());
        var buscado = await _cliente.GetFromJsonAsync<JsonElement>($"/api/chamados/{id}");
        Assert.Equal("Aberto", buscado.GetProperty("situacao").GetString());
        Assert.Equal(JsonValueKind.Null, buscado.GetProperty("solucao").ValueKind);
    }

    [Fact]
    public async Task Encerrar_SemCorpo_Retorna400EmPortuguesSemTextoEmIngles()
    {
        var id = (await CriarChamado()).GetProperty("id").GetInt32();

        var resposta = await _cliente.PostAsync($"/api/chamados/{id}/encerrar",
            new StringContent("", System.Text.Encoding.UTF8, "application/json"));

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
        var corpo = await resposta.Content.ReadAsStringAsync();
        Assert.Contains(Mensagens.SolucaoObrigatoria, corpo);
        Assert.DoesNotContain("request body is required", corpo);
        Assert.DoesNotContain("field is required", corpo);
    }

    [Fact]
    public async Task Encerrar_ChamadoJaEncerrado_Retorna409()
    {
        var id = (await CriarChamado()).GetProperty("id").GetInt32();
        await Encerrar(id);

        var resposta = await Encerrar(id, "Outra solução, que não deve ser gravada.");

        Assert.Equal(HttpStatusCode.Conflict, resposta.StatusCode);
        Assert.Contains(Mensagens.ChamadoJaEncerrado, await resposta.Content.ReadAsStringAsync());
        // A primeira solução continua valendo.
        var buscado = await _cliente.GetFromJsonAsync<JsonElement>($"/api/chamados/{id}");
        Assert.Equal(Solucao, buscado.GetProperty("solucao").GetString());
    }

    [Fact]
    public async Task Editar_ChamadoEncerrado_Retorna409()
    {
        var id = (await CriarChamado()).GetProperty("id").GetInt32();
        await Encerrar(id);

        var resposta = await _cliente.PutAsJsonAsync($"/api/chamados/{id}", new
        {
            titulo = "Tentando editar",
            prioridade = "Baixa"
        });

        Assert.Equal(HttpStatusCode.Conflict, resposta.StatusCode);
        Assert.Contains(Mensagens.ChamadoEncerradoNaoPodeSerEditado, await resposta.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Encerrar_ChamadoInexistente_Retorna404()
    {
        var resposta = await Encerrar(IdInexistente);

        Assert.Equal(HttpStatusCode.NotFound, resposta.StatusCode);
    }

    [Fact]
    public async Task IniciarAtendimento_DuasVezes_Retorna409()
    {
        var id = (await CriarChamado()).GetProperty("id").GetInt32();

        var primeira = await IniciarAtendimento(id);
        var segunda = await IniciarAtendimento(id);

        Assert.Equal(HttpStatusCode.OK, primeira.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, segunda.StatusCode);
    }

    [Fact]
    public async Task Excluir_Existente_Retorna204EDepois404()
    {
        var id = (await CriarChamado()).GetProperty("id").GetInt32();

        var exclusao = await _cliente.DeleteAsync($"/api/chamados/{id}");
        var busca = await _cliente.GetAsync($"/api/chamados/{id}");

        Assert.Equal(HttpStatusCode.NoContent, exclusao.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, busca.StatusCode);
    }

    [Fact]
    public async Task Editar_ChamadoInexistente_Retorna404()
    {
        var resposta = await _cliente.PutAsJsonAsync($"/api/chamados/{IdInexistente}", new
        {
            titulo = "Não existe",
            prioridade = "Baixa"
        });

        Assert.Equal(HttpStatusCode.NotFound, resposta.StatusCode);
    }

    [Fact]
    public async Task Excluir_ChamadoInexistente_Retorna404()
    {
        var resposta = await _cliente.DeleteAsync($"/api/chamados/{IdInexistente}");

        Assert.Equal(HttpStatusCode.NotFound, resposta.StatusCode);
    }

    [Fact]
    public async Task Criar_ComPrioridadeInvalida_Retorna400ComMensagemEmPortugues()
    {
        var resposta = await _cliente.PostAsJsonAsync("/api/chamados", new
        {
            titulo = "Prioridade que não existe",
            prioridade = "Urgente",
            solicitanteId = SolicitanteDoSeed
        });

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
        var corpo = await resposta.Content.ReadAsStringAsync();
        Assert.Contains(MensagensDaApi.PrioridadeInvalida, corpo);
        Assert.DoesNotContain("could not be converted", corpo);
    }

    [Fact]
    public async Task Editar_ComPrioridadeInvalida_Retorna400ComMensagemEmPortugues()
    {
        var id = (await CriarChamado()).GetProperty("id").GetInt32();

        var resposta = await _cliente.PutAsJsonAsync($"/api/chamados/{id}", new
        {
            titulo = "Título válido",
            prioridade = "Urgente"
        });

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
        Assert.Contains(MensagensDaApi.PrioridadeInvalida, await resposta.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task ListarPorSituacao_Encerrado_RetornaSoChamadosEncerrados()
    {
        var id = (await CriarChamado()).GetProperty("id").GetInt32();
        await Encerrar(id);

        var resposta = await _cliente.GetAsync("/api/chamados/por-situacao/Encerrado");

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        var lista = (await resposta.Content.ReadFromJsonAsync<JsonElement>()).EnumerateArray().ToList();
        Assert.Contains(lista, c => c.GetProperty("id").GetInt32() == id);
        Assert.All(lista, c => Assert.Equal("Encerrado", c.GetProperty("situacao").GetString()));
    }

    [Theory]
    [InlineData("Urgente")]
    [InlineData("7")]
    [InlineData("Aberto' OR '1'='1")]
    public async Task ListarPorSituacao_Invalida_Retorna400(string situacao)
    {
        var resposta = await _cliente.GetAsync($"/api/chamados/por-situacao/{Uri.EscapeDataString(situacao)}");

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
        Assert.Contains(MensagensDaApi.SituacaoInvalida, await resposta.Content.ReadAsStringAsync());
    }

    // Prioridade e situação seguem a mesma regra (LeitorDeEnum):
    // aceitam o nome sem diferenciar maiúsculas e recusam números.
    [Theory]
    [InlineData("2")]
    [InlineData("0")]
    public async Task Criar_ComPrioridadeEmNumero_Retorna400(string prioridade)
    {
        var resposta = await _cliente.PostAsJsonAsync("/api/chamados", new
        {
            titulo = "Prioridade em número",
            prioridade,
            solicitanteId = SolicitanteDoSeed
        });

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
        Assert.Contains(MensagensDaApi.PrioridadeInvalida, await resposta.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Criar_ComPrioridadeMinuscula_AceitaComoNaSituacao()
    {
        var resposta = await _cliente.PostAsJsonAsync("/api/chamados", new
        {
            titulo = "Prioridade minúscula",
            prioridade = "alta",
            solicitanteId = SolicitanteDoSeed
        });

        Assert.Equal(HttpStatusCode.Created, resposta.StatusCode);
        var corpo = await resposta.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Alta", corpo.GetProperty("prioridade").GetString());
    }

    [Fact]
    public async Task ListarPorSituacao_Minuscula_Retorna200()
    {
        var resposta = await _cliente.GetAsync("/api/chamados/por-situacao/emandamento");

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
    }
}
