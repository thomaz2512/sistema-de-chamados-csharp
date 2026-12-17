using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Chamados.Dominio;

namespace Chamados.Testes;

// Testes de integração das rotas de solicitantes (api/solicitantes).
public class ApiSolicitantesTestes : IClassFixture<FabricaDeTestes>
{
    private const int SolicitanteComChamados = 1;
    private const int IdInexistente = 99999;

    private readonly HttpClient _cliente;

    public ApiSolicitantesTestes(FabricaDeTestes fabrica)
    {
        _cliente = fabrica.CreateClient();
    }

    private async Task<int> CriarSolicitante(string nome = "Bruna Teste")
    {
        var resposta = await _cliente.PostAsJsonAsync("/api/solicitantes", new { nome, setor = "Financeiro" });
        Assert.Equal(HttpStatusCode.Created, resposta.StatusCode);
        var corpo = await resposta.Content.ReadFromJsonAsync<JsonElement>();
        return corpo.GetProperty("id").GetInt32();
    }

    [Fact]
    public async Task Listar_Retorna200()
    {
        var resposta = await _cliente.GetAsync("/api/solicitantes");

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
    }

    [Fact]
    public async Task Criar_ComDadosValidos_Retorna201EDepoisBuscaRetorna200()
    {
        var id = await CriarSolicitante();

        var resposta = await _cliente.GetAsync($"/api/solicitantes/{id}");

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
    }

    [Fact]
    public async Task Criar_SemNome_Retorna400ComMensagem()
    {
        var resposta = await _cliente.PostAsJsonAsync("/api/solicitantes", new { nome = "", setor = "RH" });

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
        Assert.Contains(Mensagens.NomeDoSolicitanteObrigatorio, await resposta.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Editar_Existente_Retorna200ComMesmoId()
    {
        var id = await CriarSolicitante();

        var resposta = await _cliente.PutAsJsonAsync($"/api/solicitantes/{id}", new { nome = "Bruna Alterada", setor = "Compras" });

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        var corpo = await resposta.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(id, corpo.GetProperty("id").GetInt32());
        Assert.Equal("Compras", corpo.GetProperty("setor").GetString());
    }

    [Fact]
    public async Task Editar_Inexistente_Retorna404()
    {
        var resposta = await _cliente.PutAsJsonAsync($"/api/solicitantes/{IdInexistente}", new { nome = "X", setor = "Y" });

        Assert.Equal(HttpStatusCode.NotFound, resposta.StatusCode);
    }

    [Fact]
    public async Task Excluir_SemChamados_Retorna204()
    {
        var id = await CriarSolicitante();

        var resposta = await _cliente.DeleteAsync($"/api/solicitantes/{id}");

        Assert.Equal(HttpStatusCode.NoContent, resposta.StatusCode);
    }

    [Fact]
    public async Task Excluir_ComChamados_Retorna409()
    {
        var resposta = await _cliente.DeleteAsync($"/api/solicitantes/{SolicitanteComChamados}");

        Assert.Equal(HttpStatusCode.Conflict, resposta.StatusCode);
    }

    [Fact]
    public async Task BuscarPorId_Inexistente_Retorna404()
    {
        var resposta = await _cliente.GetAsync($"/api/solicitantes/{IdInexistente}");

        Assert.Equal(HttpStatusCode.NotFound, resposta.StatusCode);
    }

    [Fact]
    public async Task Editar_ComNomeVazio_Retorna400ComMensagem()
    {
        var id = await CriarSolicitante();

        var resposta = await _cliente.PutAsJsonAsync($"/api/solicitantes/{id}", new { nome = "  ", setor = "Compras" });

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
        Assert.Contains(Mensagens.NomeDoSolicitanteObrigatorio, await resposta.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Excluir_Inexistente_Retorna404()
    {
        var resposta = await _cliente.DeleteAsync($"/api/solicitantes/{IdInexistente}");

        Assert.Equal(HttpStatusCode.NotFound, resposta.StatusCode);
    }
}
