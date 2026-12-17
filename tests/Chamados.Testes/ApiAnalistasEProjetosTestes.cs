using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Chamados.Dominio;
using Chamados.Web.Controllers.Api;
using Chamados.Web.Dados;

namespace Chamados.Testes;

// Testes da API: api/analistas, api/projetos e as mudanças em api/chamados
// (analista ao iniciar e encerrar, projeto opcional, SLA na resposta).
public class ApiAnalistasEProjetosTestes : IClassFixture<FabricaDeTestes>
{
    private const int IdInexistente = 99999;
    private const string Solucao = "Reiniciei o serviço de impressão e testei.";

    private readonly HttpClient _cliente;

    public ApiAnalistasEProjetosTestes(FabricaDeTestes fabrica)
    {
        _cliente = fabrica.CreateClient();
    }

    private async Task<JsonElement> CriarChamado(int? projetoId = null)
    {
        var resposta = await _cliente.PostAsJsonAsync("/api/chamados",
            new { titulo = "Teclado falhando", prioridade = "Alta", solicitanteId = 1, projetoId });
        Assert.Equal(HttpStatusCode.Created, resposta.StatusCode);
        return await resposta.Content.ReadFromJsonAsync<JsonElement>();
    }

    private static async Task<JsonElement> Ler(HttpResponseMessage resposta) =>
        await resposta.Content.ReadFromJsonAsync<JsonElement>();

    [Fact]
    public async Task ListarAnalistas_Retorna200ComOsDoSeed()
    {
        var lista = await _cliente.GetFromJsonAsync<JsonElement>("/api/analistas");

        Assert.True(lista.GetArrayLength() >= 5);
        Assert.Equal("Paula Mendes", lista[0].GetProperty("nome").GetString());
    }

    [Fact]
    public async Task CriarAnalista_Retorna201EBuscarPorIdEncontra()
    {
        var resposta = await _cliente.PostAsJsonAsync("/api/analistas", new { nome = "Analista Novo", equipe = "Suporte N2" });

        Assert.Equal(HttpStatusCode.Created, resposta.StatusCode);
        Assert.NotNull(resposta.Headers.Location);
        var buscado = await _cliente.GetFromJsonAsync<JsonElement>(resposta.Headers.Location);
        Assert.Equal("Analista Novo", buscado.GetProperty("nome").GetString());
        Assert.Equal("Suporte N2", buscado.GetProperty("equipe").GetString());
    }

    [Fact]
    public async Task CriarAnalista_SemNome_Retorna400()
    {
        var resposta = await _cliente.PostAsJsonAsync("/api/analistas", new { equipe = "Suporte N1" });

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
        Assert.Contains(Mensagens.NomeDoAnalistaObrigatorio, await resposta.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task BuscarAnalistaEProjetoInexistentes_Retornam404()
    {
        Assert.Equal(HttpStatusCode.NotFound, (await _cliente.GetAsync($"/api/analistas/{IdInexistente}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _cliente.GetAsync($"/api/projetos/{IdInexistente}")).StatusCode);
    }

    [Fact]
    public async Task CriarProjeto_Retorna201Ativo_ESemNomeRetorna400()
    {
        var criado = await _cliente.PostAsJsonAsync("/api/projetos", new { nome = "Troca de monitores" });
        var semNome = await _cliente.PostAsJsonAsync("/api/projetos", new { descricao = "sem nome" });

        Assert.Equal(HttpStatusCode.Created, criado.StatusCode);
        Assert.True((await Ler(criado)).GetProperty("ativo").GetBoolean());
        Assert.Equal(HttpStatusCode.BadRequest, semNome.StatusCode);
        Assert.Contains(Mensagens.NomeDoProjetoObrigatorio, await semNome.Content.ReadAsStringAsync());
        var lista = await _cliente.GetFromJsonAsync<JsonElement>("/api/projetos");
        Assert.True(lista.GetArrayLength() >= 5);
    }

    [Fact]
    public async Task CriarChamado_ComProjeto_DevolveNomeDoProjetoEPrazoSla()
    {
        var chamado = await CriarChamado(DadosIniciais.ProjetoEmail);

        Assert.Equal(DadosIniciais.ProjetoEmail, chamado.GetProperty("projetoId").GetInt32());
        Assert.Equal("Migração de e-mail", chamado.GetProperty("nomeDoProjeto").GetString());
        // Prioridade Alta: prazo de 1 dia a partir da abertura.
        var abertura = chamado.GetProperty("dataAbertura").GetDateTime();
        Assert.Equal(abertura.AddDays(Sla.DiasParaAlta), chamado.GetProperty("prazoSla").GetDateTime());
        Assert.Equal(nameof(SituacaoDoSla.VenceEmBreve), chamado.GetProperty("situacaoSla").GetString());
        Assert.Equal(JsonValueKind.Null, chamado.GetProperty("analistaId").ValueKind);
    }

    [Fact]
    public async Task CriarChamado_ProjetoInexistente_Retorna400()
    {
        var resposta = await _cliente.PostAsJsonAsync("/api/chamados",
            new { titulo = "Projeto errado", prioridade = "Baixa", solicitanteId = 1, projetoId = IdInexistente });

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
        Assert.Contains(MensagensDaApi.ProjetoInexistente, await resposta.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task EditarChamado_ProjetoInexistente_Retorna400_ESemProjetoTiraDoProjeto()
    {
        var id = (await CriarChamado(DadosIniciais.ProjetoVpn)).GetProperty("id").GetInt32();

        var errado = await _cliente.PutAsJsonAsync($"/api/chamados/{id}",
            new { titulo = "Teclado falhando", prioridade = "Alta", projetoId = IdInexistente });
        var semProjeto = await _cliente.PutAsJsonAsync($"/api/chamados/{id}",
            new { titulo = "Teclado falhando", prioridade = "Alta" });

        Assert.Equal(HttpStatusCode.BadRequest, errado.StatusCode);
        Assert.Equal(HttpStatusCode.OK, semProjeto.StatusCode);
        Assert.Equal(JsonValueKind.Null, (await Ler(semProjeto)).GetProperty("projetoId").ValueKind);
    }

    [Fact]
    public async Task IniciarAtendimento_ComAnalista_Retorna200ComNomeDoAnalista()
    {
        var id = (await CriarChamado()).GetProperty("id").GetInt32();

        var resposta = await _cliente.PostAsJsonAsync($"/api/chamados/{id}/iniciar-atendimento",
            new { analistaId = DadosIniciais.AnalistaSofia });

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        var corpo = await Ler(resposta);
        Assert.Equal(nameof(Situacao.EmAndamento), corpo.GetProperty("situacao").GetString());
        Assert.Equal("Sofia Rezende", corpo.GetProperty("nomeDoAnalista").GetString());
    }

    [Fact]
    public async Task IniciarAtendimento_SemCorpoOuSemAnalista_Retorna400()
    {
        var id = (await CriarChamado()).GetProperty("id").GetInt32();

        var semCorpo = await _cliente.PostAsync($"/api/chamados/{id}/iniciar-atendimento",
            new StringContent("", System.Text.Encoding.UTF8, "application/json"));
        var semAnalista = await _cliente.PostAsJsonAsync($"/api/chamados/{id}/iniciar-atendimento", new { });

        Assert.Equal(HttpStatusCode.BadRequest, semCorpo.StatusCode);
        Assert.Contains(Mensagens.AnalistaObrigatorio, await semCorpo.Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.BadRequest, semAnalista.StatusCode);
        Assert.Contains(Mensagens.AnalistaObrigatorio, await semAnalista.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task IniciarAtendimento_AnalistaInexistente_Retorna400EContinuaAberto()
    {
        var id = (await CriarChamado()).GetProperty("id").GetInt32();

        var resposta = await _cliente.PostAsJsonAsync($"/api/chamados/{id}/iniciar-atendimento", new { analistaId = IdInexistente });

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
        Assert.Contains(MensagensDaApi.AnalistaInexistente, await resposta.Content.ReadAsStringAsync());
        var chamado = await _cliente.GetFromJsonAsync<JsonElement>($"/api/chamados/{id}");
        Assert.Equal(nameof(Situacao.Aberto), chamado.GetProperty("situacao").GetString());
    }

    [Fact]
    public async Task IniciarAtendimento_ChamadoInexistente_Retorna404()
    {
        var resposta = await _cliente.PostAsJsonAsync($"/api/chamados/{IdInexistente}/iniciar-atendimento", new { analistaId = 1 });

        Assert.Equal(HttpStatusCode.NotFound, resposta.StatusCode);
    }

    [Fact]
    public async Task Encerrar_SemAnalista_Retorna400EContinuaAberto()
    {
        var id = (await CriarChamado()).GetProperty("id").GetInt32();

        var resposta = await _cliente.PostAsJsonAsync($"/api/chamados/{id}/encerrar", new { solucao = Solucao });

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
        Assert.Contains(Mensagens.AnalistaObrigatorio, await resposta.Content.ReadAsStringAsync());
        var chamado = await _cliente.GetFromJsonAsync<JsonElement>($"/api/chamados/{id}");
        Assert.Equal(nameof(Situacao.Aberto), chamado.GetProperty("situacao").GetString());
    }

    [Fact]
    public async Task Encerrar_AnalistaInexistente_Retorna400()
    {
        var id = (await CriarChamado()).GetProperty("id").GetInt32();

        var resposta = await _cliente.PostAsJsonAsync($"/api/chamados/{id}/encerrar", new { solucao = Solucao, analistaId = IdInexistente });

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
        Assert.Contains(MensagensDaApi.AnalistaInexistente, await resposta.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Encerrar_ComAnalista_GravaQuemEncerrou_EEncerrarDeNovoRetorna409()
    {
        var id = (await CriarChamado()).GetProperty("id").GetInt32();
        await _cliente.PostAsJsonAsync($"/api/chamados/{id}/iniciar-atendimento", new { analistaId = DadosIniciais.AnalistaPaula });

        var resposta = await _cliente.PostAsJsonAsync($"/api/chamados/{id}/encerrar",
            new { solucao = Solucao, analistaId = DadosIniciais.AnalistaTiago });
        var deNovo = await _cliente.PostAsJsonAsync($"/api/chamados/{id}/encerrar",
            new { solucao = Solucao, analistaId = DadosIniciais.AnalistaPaula });

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        var corpo = await Ler(resposta);
        Assert.Equal("Tiago Barbosa", corpo.GetProperty("nomeDoAnalista").GetString());
        Assert.Equal(nameof(SituacaoDoSla.CumpridoNoPrazo), corpo.GetProperty("situacaoSla").GetString());
        Assert.Equal(HttpStatusCode.Conflict, deNovo.StatusCode);
    }
}
