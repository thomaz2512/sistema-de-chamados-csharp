using System.Net;
using System.Text.RegularExpressions;
using Chamados.Dominio;
using Chamados.Web.ViewModels;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Chamados.Testes;

// Testes de integração das telas MVC: pedem as páginas como um navegador faria
// e conferem o HTML devolvido. O cliente guarda cookies (precisa do cookie do anti-forgery).
public class TelasChamadosTestes : IClassFixture<FabricaDeTestes>
{
    // Chamados do seed (Dados/DadosIniciais.cs).
    private const string TituloAberto = "Impressora não imprime";
    private const string TituloEmAndamento = "Sem acesso ao e-mail";
    private const int IdAbertoDoSeed = 1;
    private const int IdEmAndamentoDoSeed = 2;
    private const int IdEncerradoDoSeed = 3;
    private const int IdInexistente = 99999;
    private const string AnalistaDoSeed = "1";
    private const string Solucao = "Troquei o toner e imprimi uma página de teste.";

    private readonly HttpClient _cliente;

    public TelasChamadosTestes(FabricaDeTestes fabrica)
    {
        // Sem seguir redirecionamentos, para conferir o 302 do PRG.
        _cliente = fabrica.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
    }

    // O Razor escapa acentos no HTML (ã vira &#xE3;), então comparamos com o texto decodificado.
    private static async Task<string> LerHtml(HttpResponseMessage resposta) =>
        WebUtility.HtmlDecode(await resposta.Content.ReadAsStringAsync());

    // Lê o token anti-forgery do formulário, como o navegador faz ao enviar.
    private async Task<string> LerToken(string endereco)
    {
        var html = await _cliente.GetStringAsync(endereco);
        var achado = Regex.Match(html, "name=\"__RequestVerificationToken\" type=\"hidden\" value=\"([^\"]+)\"");
        Assert.True(achado.Success, "O formulário não tem o token anti-forgery.");
        return achado.Groups[1].Value;
    }

    private async Task<HttpResponseMessage> Enviar(string endereco, string paginaDoFormulario, Dictionary<string, string> campos)
    {
        var token = await LerToken(paginaDoFormulario);
        var dados = new Dictionary<string, string>(campos) { ["__RequestVerificationToken"] = token };
        return await _cliente.PostAsync(endereco, new FormUrlEncodedContent(dados));
    }

    [Fact]
    public async Task PaginaInicial_MostraListaComChamadoDoSeed()
    {
        var resposta = await _cliente.GetAsync("/");

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        Assert.Contains(TituloAberto, await LerHtml(resposta));
    }

    [Fact]
    public async Task Index_FiltroEmAndamento_MostraSoChamadosEmAndamento()
    {
        var resposta = await _cliente.GetAsync("/Chamados?situacao=EmAndamento");

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        var html = await LerHtml(resposta);
        Assert.Contains(TituloEmAndamento, html);
        Assert.DoesNotContain(TituloAberto, html);
    }

    // Regressão do chamado docs/chamados/01: o botão Editar sumia em chamados Em andamento.
    // Só encerrado perde os botões; Aberto e EmAndamento continuam editáveis.
    [Theory]
    [InlineData(IdAbertoDoSeed)]
    [InlineData(IdEmAndamentoDoSeed)]
    public async Task Detalhes_ChamadoNaoEncerrado_MostraBotoesEditarEEncerrar(int id)
    {
        var html = await LerHtml(await _cliente.GetAsync($"/Chamados/Detalhes/{id}"));

        Assert.Contains($"href=\"/Chamados/Editar/{id}\"", html);
        Assert.Contains($"href=\"/Chamados/Encerrar/{id}\"", html);
    }

    [Fact]
    public async Task Detalhes_ChamadoEncerrado_NaoMostraBotoesEditarEEncerrar()
    {
        var html = await LerHtml(await _cliente.GetAsync($"/Chamados/Detalhes/{IdEncerradoDoSeed}"));

        Assert.DoesNotContain($"href=\"/Chamados/Editar/{IdEncerradoDoSeed}\"", html);
        Assert.DoesNotContain($"href=\"/Chamados/Encerrar/{IdEncerradoDoSeed}\"", html);
    }

    // Melhoria do chamado docs/chamados/02: tempo em aberto na lista e nos detalhes.
    // O chamado 3 do seed foi aberto e encerrado no mesmo dia (03/12/2026): levou 0 dias.
    [Fact]
    public async Task Detalhes_ChamadoEncerrado_MostraEmQuantosDiasFoiResolvido()
    {
        var html = await LerHtml(await _cliente.GetAsync($"/Chamados/Detalhes/{IdEncerradoDoSeed}"));

        Assert.Contains("Resolvido em 0 dias", html);
    }

    [Fact]
    public async Task Index_ChamadoAberto_MostraHaQuantosDiasEstaAberto()
    {
        // O chamado 1 do seed foi aberto em 01/12/2026; a conta depende do dia em que o teste roda.
        var dias = (DateTime.Today - new DateTime(2026, 12, 1)).Days;
        var esperado = TextosDaTela.TempoEmAberto(dias, estaEncerrado: false);

        var html = await LerHtml(await _cliente.GetAsync("/Chamados"));

        Assert.Contains(esperado, html);
    }

    [Fact]
    public async Task Index_FiltroInvalido_AvisaEMostraTodos()
    {
        var resposta = await _cliente.GetAsync("/Chamados?situacao=2");

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        var html = await LerHtml(resposta);
        Assert.Contains(TextosDaTela.SituacaoInvalida, html);
        Assert.Contains(TituloAberto, html);
    }

    [Theory]
    [InlineData("/Chamados/Detalhes/{0}")]
    [InlineData("/Chamados/Editar/{0}")]
    [InlineData("/Chamados/Encerrar/{0}")]
    public async Task Paginas_IdInexistente_Retornam404(string endereco)
    {
        var resposta = await _cliente.GetAsync(string.Format(endereco, IdInexistente));

        Assert.Equal(HttpStatusCode.NotFound, resposta.StatusCode);
    }

    [Fact]
    public async Task EditarGet_ChamadoEncerrado_MostraAvisoSemFormulario()
    {
        var resposta = await _cliente.GetAsync($"/Chamados/Editar/{IdEncerradoDoSeed}");

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        var html = await LerHtml(resposta);
        Assert.Contains(Mensagens.ChamadoEncerradoNaoPodeSerEditado, html);
        Assert.DoesNotContain("<form", html);
    }

    [Fact]
    public async Task CriarPost_ComDadosValidos_RedirecionaParaDetalhesComMensagem()
    {
        var resposta = await Enviar("/Chamados/Criar", "/Chamados/Criar", new()
        {
            ["Titulo"] = "Webcam não liga",
            ["Prioridade"] = "Alta",
            ["SolicitanteId"] = "2"
        });

        // PRG: 302 para a página de detalhes do chamado novo.
        Assert.Equal(HttpStatusCode.Redirect, resposta.StatusCode);
        var destino = resposta.Headers.Location!.ToString();
        Assert.StartsWith("/Chamados/Detalhes/", destino);

        var html = await LerHtml(await _cliente.GetAsync(destino));
        Assert.Contains("Webcam não liga", html);
        Assert.Contains(TextosDaTela.ChamadoCriado, html);
        Assert.Contains("Aberto", html);
    }

    [Fact]
    public async Task CriarPost_SemTitulo_MostraErroNaMesmaTela()
    {
        var resposta = await Enviar("/Chamados/Criar", "/Chamados/Criar", new()
        {
            ["Titulo"] = "",
            ["Prioridade"] = "Baixa",
            ["SolicitanteId"] = "1"
        });

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        Assert.Contains(Mensagens.TituloObrigatorio, await LerHtml(resposta));
    }

    [Fact]
    public async Task CriarPost_SemToken_Retorna400()
    {
        var resposta = await _cliente.PostAsync("/Chamados/Criar", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Titulo"] = "Sem token",
            ["Prioridade"] = "Baixa",
            ["SolicitanteId"] = "1"
        }));

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
    }

    [Fact]
    public async Task EditarPost_ChamadoEncerrado_MostraErroDaRegra()
    {
        // O GET do encerrado não tem formulário, então o token vem da página Criar
        // (o token vale para qualquer formulário do mesmo usuário).
        var resposta = await Enviar($"/Chamados/Editar/{IdEncerradoDoSeed}", "/Chamados/Criar", new()
        {
            ["Titulo"] = "Tentando editar",
            ["Prioridade"] = "Baixa"
        });

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        Assert.Contains(Mensagens.ChamadoEncerradoNaoPodeSerEditado, await LerHtml(resposta));
    }

    [Fact]
    public async Task EncerrarPost_ChamadoAberto_EncerraEDepoisNaoDeixaEncerrarDeNovo()
    {
        var criado = await Enviar("/Chamados/Criar", "/Chamados/Criar", new()
        {
            ["Titulo"] = "Chamado para encerrar",
            ["Prioridade"] = "Media",
            ["SolicitanteId"] = "1"
        });
        var detalhes = criado.Headers.Location!.ToString();
        var id = detalhes.Split('/').Last();

        var encerrado = await Enviar($"/Chamados/Encerrar/{id}", $"/Chamados/Encerrar/{id}",
            new() { ["Solucao"] = Solucao, ["AnalistaId"] = AnalistaDoSeed });
        Assert.Equal(HttpStatusCode.Redirect, encerrado.StatusCode);
        var html = await LerHtml(await _cliente.GetAsync(detalhes));
        Assert.Contains(TextosDaTela.ChamadoEncerrado, html);
        Assert.Contains(Solucao, html);

        var deNovo = await Enviar($"/Chamados/Encerrar/{id}", "/Chamados/Criar", new());
        Assert.Equal(HttpStatusCode.Redirect, deNovo.StatusCode);
        Assert.Contains(Mensagens.ChamadoJaEncerrado, await LerHtml(await _cliente.GetAsync(detalhes)));
    }

    // Regressão (overposting): um campo "Id" no corpo do POST não pode trocar o chamado da URL.
    // Cria dois chamados próprios para não depender da ordem dos outros testes.
    [Fact]
    public async Task EditarPost_ComIdDeOutroChamadoNoCorpo_SoAlteraOChamadoDaUrl()
    {
        var idDaUrl = await CriarChamado("Chamado da URL");
        var idDoCorpo = await CriarChamado("Chamado que não pode mudar");

        var resposta = await Enviar($"/Chamados/Editar/{idDaUrl}", "/Chamados/Criar", new()
        {
            ["Id"] = idDoCorpo,
            ["Titulo"] = "Editado pelo corpo",
            ["Prioridade"] = "Baixa"
        });

        Assert.Equal(HttpStatusCode.Redirect, resposta.StatusCode);
        Assert.Equal($"/Chamados/Detalhes/{idDaUrl}", resposta.Headers.Location!.ToString());
        Assert.Contains("Editado pelo corpo", await LerHtml(await _cliente.GetAsync($"/Chamados/Detalhes/{idDaUrl}")));
        var outro = await LerHtml(await _cliente.GetAsync($"/Chamados/Detalhes/{idDoCorpo}"));
        Assert.Contains("Chamado que não pode mudar", outro);
        Assert.DoesNotContain("Editado pelo corpo", outro);
    }

    // O mesmo truque no Encerrar: Id no corpo não pode encerrar outro chamado.
    [Fact]
    public async Task EncerrarPost_ComIdDeOutroChamadoNoCorpo_SoEncerraOChamadoDaUrl()
    {
        var idDaUrl = await CriarChamado("Encerrar este");
        var idDoCorpo = await CriarChamado("Não encerrar este");

        await Enviar($"/Chamados/Encerrar/{idDaUrl}", "/Chamados/Criar",
            new() { ["Id"] = idDoCorpo, ["Solucao"] = Solucao, ["AnalistaId"] = AnalistaDoSeed });

        Assert.Contains("situacao-encerrado", await LerHtml(await _cliente.GetAsync($"/Chamados/Detalhes/{idDaUrl}")));
        Assert.Contains("situacao-aberto", await LerHtml(await _cliente.GetAsync($"/Chamados/Detalhes/{idDoCorpo}")));
    }

    // Prioridade segue a mesma regra da API (LeitorDeEnum): números são recusados.
    [Theory]
    [InlineData("2")]
    [InlineData("7")]
    [InlineData("Urgente")]
    public async Task CriarPost_PrioridadeQueNaoEhNome_MostraErroEmPortugues(string prioridade)
    {
        var resposta = await Enviar("/Chamados/Criar", "/Chamados/Criar", new()
        {
            ["Titulo"] = "Prioridade estranha",
            ["Prioridade"] = prioridade,
            ["SolicitanteId"] = "1"
        });

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        var html = await LerHtml(resposta);
        Assert.Contains(TextosDaTela.PrioridadeInvalida, html);
        Assert.DoesNotContain("is invalid", html);
    }

    [Fact]
    public async Task CriarPost_SolicitanteQueNaoEhNumero_MostraErroEmPortugues()
    {
        var resposta = await Enviar("/Chamados/Criar", "/Chamados/Criar", new()
        {
            ["Titulo"] = "Solicitante estranho",
            ["Prioridade"] = "Baixa",
            ["SolicitanteId"] = "abc"
        });

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        var html = await LerHtml(resposta);
        Assert.Contains("não é válido", html);
        Assert.DoesNotContain("is not valid", html);
    }

    // Solução obrigatória na tela de encerrar (pedido do João).
    [Theory]
    [InlineData("", Mensagens.SolucaoObrigatoria)]
    [InlineData("curta", Mensagens.SolucaoMuitoCurta)]
    public async Task EncerrarPost_SemSolucaoOuCurta_MostraErroENaoEncerra(string solucao, string mensagem)
    {
        var id = await CriarChamado("Encerrar sem solução");

        var resposta = await Enviar($"/Chamados/Encerrar/{id}", $"/Chamados/Encerrar/{id}",
            new() { ["Solucao"] = solucao, ["AnalistaId"] = AnalistaDoSeed });

        // Volta a mesma tela (200), com o erro e com o texto digitado no campo.
        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        var html = await LerHtml(resposta);
        Assert.Contains(mensagem, html);
        // O Razor coloca uma quebra de linha logo depois de <textarea ...>, por isso o \s*.
        Assert.Matches("<textarea[^>]*name=\"Solucao\"[^>]*>\\s*" + Regex.Escape(solucao) + "</textarea>", html);
        Assert.Contains("situacao-aberto", await LerHtml(await _cliente.GetAsync($"/Chamados/Detalhes/{id}")));
    }

    // Só espaços além do mínimo: o [MinLength] aceita, mas o domínio faz Trim e recusa.
    [Fact]
    public async Task EncerrarPost_SolucaoSoComEspacosEmVolta_MostraErroDoDominio()
    {
        var id = await CriarChamado("Encerrar com espaços");

        var resposta = await Enviar($"/Chamados/Encerrar/{id}", $"/Chamados/Encerrar/{id}",
            new() { ["Solucao"] = "   ok        ", ["AnalistaId"] = AnalistaDoSeed });

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        Assert.Contains(Mensagens.SolucaoMuitoCurta, await LerHtml(resposta));
        Assert.Contains("situacao-aberto", await LerHtml(await _cliente.GetAsync($"/Chamados/Detalhes/{id}")));
    }

    [Fact]
    public async Task EncerrarGet_MostraCampoDaSolucao()
    {
        var id = await CriarChamado("Ver campo da solução");

        var html = await LerHtml(await _cliente.GetAsync($"/Chamados/Encerrar/{id}"));

        Assert.Contains("name=\"Solucao\"", html);
        Assert.Contains("O que foi feito para resolver?", html);
    }

    // Segurança (XSS): o texto digitado aparece como texto, nunca como HTML.
    [Fact]
    public async Task Detalhes_SolucaoComScript_SaiEscapada()
    {
        var id = await CriarChamado("Solução com script");
        await Enviar($"/Chamados/Encerrar/{id}", $"/Chamados/Encerrar/{id}",
            new() { ["Solucao"] = "<script>alert('x')</script> resolvido", ["AnalistaId"] = AnalistaDoSeed });

        // Aqui lemos o HTML cru (sem decodificar), como o navegador recebe.
        var cru = await (await _cliente.GetAsync($"/Chamados/Detalhes/{id}")).Content.ReadAsStringAsync();

        Assert.DoesNotContain("<script>alert", cru);
        Assert.Contains("&lt;script&gt;", cru);
    }

    [Fact]
    public async Task Detalhes_SolucaoComQuebraDeLinha_UsaClasseQueMantemAsLinhas()
    {
        var id = await CriarChamado("Solução em duas linhas");
        await Enviar($"/Chamados/Encerrar/{id}", $"/Chamados/Encerrar/{id}",
            new() { ["Solucao"] = "Linha 1: reiniciei.\nLinha 2: testei.", ["AnalistaId"] = AnalistaDoSeed });

        var html = await LerHtml(await _cliente.GetAsync($"/Chamados/Detalhes/{id}"));

        Assert.Contains("<dd class=\"solucao\">Linha 1: reiniciei.\nLinha 2: testei.</dd>", html);
    }

    [Fact]
    public async Task Detalhes_ChamadoEncerradoDoSeed_MostraSolucao()
    {
        var html = await LerHtml(await _cliente.GetAsync($"/Chamados/Detalhes/{IdEncerradoDoSeed}"));

        Assert.Contains("Instalei o leitor de PDF", html);
    }

    // Cria um chamado pela tela e devolve o Id (lido do redirecionamento para Detalhes).
    private async Task<string> CriarChamado(string titulo)
    {
        var resposta = await Enviar("/Chamados/Criar", "/Chamados/Criar", new()
        {
            ["Titulo"] = titulo,
            ["Prioridade"] = "Media",
            ["SolicitanteId"] = "1"
        });
        Assert.Equal(HttpStatusCode.Redirect, resposta.StatusCode);
        return resposta.Headers.Location!.ToString().Split('/').Last();
    }
}
