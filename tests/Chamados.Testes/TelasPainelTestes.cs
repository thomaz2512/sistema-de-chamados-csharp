using System.Net;
using System.Net.Http.Json;
using System.Text.RegularExpressions;
using Chamados.Dominio;
using Chamados.Web.Dados;
using Chamados.Web.ViewModels;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Chamados.Testes;

// Telas novas: painel, analistas, projetos, iniciar atendimento e encerrar com analista.
// Cada teste cria a própria fábrica (banco próprio), porque o painel conta TODOS os chamados
// e outro teste criando chamados no mesmo banco mudaria os números.
public class TelasPainelTestes
{
    private static readonly string[] TitulosDasSecoes =
    {
        "Resumo", "Para discutir na reunião", "SLA por prioridade", "Analistas",
        "Projetos com chamados abertos", "Chamados não encerrados por setor do solicitante"
    };

    private static HttpClient NovoCliente(FabricaDeTestes fabrica) =>
        fabrica.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

    private static async Task<string> LerHtml(HttpResponseMessage resposta) =>
        WebUtility.HtmlDecode(await resposta.Content.ReadAsStringAsync());

    // Lê o número de um cartão do painel pelo atributo data-indicador.
    private static string Indicador(string html, string nome)
    {
        var achado = Regex.Match(html, $"data-indicador=\"{nome}\">([^<]+)<");
        Assert.True(achado.Success, $"Cartão {nome} não encontrado.");
        return achado.Groups[1].Value;
    }

    private static async Task<HttpResponseMessage> Enviar(HttpClient cliente, string endereco, string paginaDoFormulario,
        Dictionary<string, string> campos)
    {
        var html = await cliente.GetStringAsync(paginaDoFormulario);
        var token = Regex.Match(html, "name=\"__RequestVerificationToken\" type=\"hidden\" value=\"([^\"]+)\"").Groups[1].Value;
        var dados = new Dictionary<string, string>(campos) { ["__RequestVerificationToken"] = token };
        return await cliente.PostAsync(endereco, new FormUrlEncodedContent(dados));
    }

    [Fact]
    public async Task Painel_SemFiltro_Retorna200ComAsSecoesEPeriodoDe7Dias()
    {
        using var fabrica = new FabricaDeTestes();
        var resposta = await NovoCliente(fabrica).GetAsync("/Painel");

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        var html = await LerHtml(resposta);
        Assert.All(TitulosDasSecoes, titulo => Assert.Contains(titulo, html));
        Assert.Contains("últimos 7 dias", html);
        Assert.Contains("Gerado em", html);
    }

    [Theory]
    [InlineData("30", "últimos 30 dias")]
    [InlineData("90", "últimos 90 dias")]
    [InlineData("5", "últimos 7 dias")] // fora da lista: volta para o padrão
    [InlineData("abc", "últimos 7 dias")]
    public async Task Painel_FiltroDePeriodo_MostraOPeriodoCerto(string dias, string esperado)
    {
        using var fabrica = new FabricaDeTestes();
        var resposta = await NovoCliente(fabrica).GetAsync($"/Painel?dias={dias}");

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        Assert.Contains(esperado, await LerHtml(resposta));
    }

    [Fact]
    public async Task Painel_ComDadosDeExemplo_NumerosBatemComContagemNoBanco()
    {
        using var fabrica = new FabricaDeTestes();
        var cliente = NovoCliente(fabrica);
        using var escopo = fabrica.Services.CreateScope();
        var banco = escopo.ServiceProvider.GetRequiredService<AppDbContext>();
        DadosDeExemplo.Carregar(banco, DateTime.Now);

        var html = await LerHtml(await cliente.GetAsync("/Painel?dias=30"));

        // Contagem feita aqui no teste, direto nos dados, sem passar pelo PainelController.
        var agora = DateTime.Now;
        var todos = await banco.Chamados.AsNoTracking().ToListAsync();
        var naoEncerrados = todos.Where(c => !c.EstaEncerrado).ToList();
        var encerrados30 = todos.Where(c => c.EstaEncerrado && c.DataEncerramento >= agora.AddDays(-30)).ToList();
        Assert.Equal(todos.Count(c => c.Situacao == Situacao.Aberto).ToString(), Indicador(html, "abertos-agora"));
        Assert.Equal(todos.Count(c => c.Situacao == Situacao.EmAndamento).ToString(), Indicador(html, "em-andamento-agora"));
        Assert.Equal(encerrados30.Count.ToString(), Indicador(html, "encerrados-no-periodo"));
        Assert.Equal(naoEncerrados.Count(c => c.SituacaoSla(agora) == SituacaoDoSla.Atrasado).ToString(), Indicador(html, "atrasados-agora"));
        var noPrazo = encerrados30.Count(c => c.SituacaoSla(agora) == SituacaoDoSla.CumpridoNoPrazo);
        Assert.Equal(TextosDaTela.Porcentagem(noPrazo, encerrados30.Count), Indicador(html, "sla-cumprido"));
        Assert.True(int.Parse(Indicador(html, "atrasados-agora")) > 0, "Os exemplos deveriam ter chamados atrasados.");

        // Todo projeto com chamado não encerrado aparece; o analista sem chamados (Rodrigo) também.
        var idsDeProjetosAbertos = naoEncerrados.Where(c => c.ProjetoId != null).Select(c => c.ProjetoId).Distinct().ToList();
        Assert.NotEmpty(idsDeProjetosAbertos);
        foreach (var projeto in banco.Projetos.Where(p => idsDeProjetosAbertos.Contains(p.Id)))
        {
            Assert.Contains($"?projetoId={projeto.Id}\"", html);
        }

        Assert.Contains("Rodrigo Campos", html);
        // Lista "para discutir" tem link para o Detalhes de um atrasado.
        var umAtrasado = naoEncerrados.First(c => c.SituacaoSla(agora) == SituacaoDoSla.Atrasado);
        Assert.Contains($"href=\"/Chamados/Detalhes/{umAtrasado.Id}\"", html);
    }

    [Fact]
    public async Task Painel_PeriodoMaior_TemMaisOuIgualEncerrados()
    {
        using var fabrica = new FabricaDeTestes();
        var cliente = NovoCliente(fabrica);
        using (var escopo = fabrica.Services.CreateScope())
        {
            DadosDeExemplo.Carregar(escopo.ServiceProvider.GetRequiredService<AppDbContext>(), DateTime.Now);
        }

        var em7 = int.Parse(Indicador(await LerHtml(await cliente.GetAsync("/Painel")), "encerrados-no-periodo"));
        var em30 = int.Parse(Indicador(await LerHtml(await cliente.GetAsync("/Painel?dias=30")), "encerrados-no-periodo"));

        Assert.True(em30 > em7, $"30 dias ({em30}) deveria ter mais encerrados que 7 dias ({em7}).");
    }

    [Fact]
    public async Task EncerrarPost_SemAnalista_MostraErroENaoEncerra()
    {
        using var fabrica = new FabricaDeTestes();
        var cliente = NovoCliente(fabrica);

        var resposta = await Enviar(cliente, "/Chamados/Encerrar/1", "/Chamados/Encerrar/1",
            new() { ["Solucao"] = "Troquei o toner e imprimi uma página de teste." });

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        Assert.Contains(Mensagens.AnalistaObrigatorio, await LerHtml(resposta));
        Assert.Contains("situacao-aberto", await LerHtml(await cliente.GetAsync("/Chamados/Detalhes/1")));
    }

    [Fact]
    public async Task IniciarAtendimento_PelaTela_ExigeAnalista_EComAnalistaMostraNoDetalhes()
    {
        using var fabrica = new FabricaDeTestes();
        var cliente = NovoCliente(fabrica);

        var semAnalista = await Enviar(cliente, "/Chamados/IniciarAtendimento/1", "/Chamados/IniciarAtendimento/1", new());
        Assert.Equal(HttpStatusCode.OK, semAnalista.StatusCode);
        Assert.Contains(Mensagens.AnalistaObrigatorio, await LerHtml(semAnalista));

        var comAnalista = await Enviar(cliente, "/Chamados/IniciarAtendimento/1", "/Chamados/IniciarAtendimento/1",
            new() { ["AnalistaId"] = DadosIniciais.AnalistaDiego.ToString() });
        Assert.Equal(HttpStatusCode.Redirect, comAnalista.StatusCode);
        var detalhes = await LerHtml(await cliente.GetAsync("/Chamados/Detalhes/1"));
        Assert.Contains("situacao-emandamento", detalhes);
        Assert.Contains("Diego Martins", detalhes);
    }

    [Fact]
    public async Task Detalhes_ChamadoAntigoSemAnalista_MostraSemAnalistaEPrazoSla()
    {
        using var fabrica = new FabricaDeTestes();
        var html = await LerHtml(await NovoCliente(fabrica).GetAsync("/Chamados/Detalhes/3"));

        Assert.Contains(TextosDaTela.SemAnalista, html);
        Assert.Contains("Prazo do SLA", html);
        Assert.Contains(TextosDaTela.Nome(SituacaoDoSla.CumpridoNoPrazo), html);
    }

    [Fact]
    public async Task CriarPost_ComProjeto_MostraProjetoNoDetalhes_EFiltroDaListaAcha()
    {
        using var fabrica = new FabricaDeTestes();
        var cliente = NovoCliente(fabrica);

        var criado = await Enviar(cliente, "/Chamados/Criar", "/Chamados/Criar", new()
        {
            ["Titulo"] = "Notebook sem bateria",
            ["Prioridade"] = "Baixa",
            ["SolicitanteId"] = "1",
            ["ProjetoId"] = DadosIniciais.ProjetoNotebooks.ToString()
        });

        Assert.Equal(HttpStatusCode.Redirect, criado.StatusCode);
        Assert.Contains("Novos notebooks do Financeiro", await LerHtml(await cliente.GetAsync(criado.Headers.Location!.ToString())));
        var filtrada = await LerHtml(await cliente.GetAsync($"/Chamados?projetoId={DadosIniciais.ProjetoNotebooks}"));
        Assert.Contains("Notebook sem bateria", filtrada);
        Assert.DoesNotContain("Impressora não imprime", filtrada);
    }

    [Fact]
    public async Task CriarPost_ProjetoInexistente_MostraErro()
    {
        using var fabrica = new FabricaDeTestes();
        var resposta = await Enviar(NovoCliente(fabrica), "/Chamados/Criar", "/Chamados/Criar", new()
        {
            ["Titulo"] = "Projeto errado",
            ["Prioridade"] = "Baixa",
            ["SolicitanteId"] = "1",
            ["ProjetoId"] = "99999"
        });

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        Assert.Contains(TextosDaTela.ProjetoInexistente, await LerHtml(resposta));
    }

    // Pendência conhecida: abertura no futuro derrubava a lista com erro 500 (DiasEmAberto lançava exceção).
    [Fact]
    public async Task Lista_ComChamadoAbertoNoFuturo_Abre200()
    {
        using var fabrica = new FabricaDeTestes();
        var cliente = NovoCliente(fabrica);
        using (var escopo = fabrica.Services.CreateScope())
        {
            var banco = escopo.ServiceProvider.GetRequiredService<AppDbContext>();
            var chamado = banco.Chamados.Find(1)!;
            banco.Entry(chamado).Property(c => c.DataAbertura).CurrentValue = DateTime.Now.AddDays(10);
            banco.SaveChanges();
        }

        Assert.Equal(HttpStatusCode.OK, (await cliente.GetAsync("/")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await cliente.GetAsync("/Chamados/Detalhes/1")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await cliente.GetAsync("/Painel")).StatusCode);
    }

    // XSS: nomes com <script> aparecem como texto (o Razor escapa), nunca como código.
    [Fact]
    public async Task NomeDeAnalistaEProjetoComScript_AparecemEscapados()
    {
        using var fabrica = new FabricaDeTestes();
        var cliente = NovoCliente(fabrica);
        const string Script = "<script>alert('x')</script>";
        var analista = await (await cliente.PostAsJsonAsync("/api/analistas", new { nome = Script + " Ana" }))
            .Content.ReadFromJsonAsync<System.Text.Json.JsonElement>();
        var projeto = await (await cliente.PostAsJsonAsync("/api/projetos", new { nome = Script + " Proj" }))
            .Content.ReadFromJsonAsync<System.Text.Json.JsonElement>();
        var chamado = await (await cliente.PostAsJsonAsync("/api/chamados", new
        {
            titulo = "Teste de XSS",
            prioridade = "Media",
            solicitanteId = 1,
            projetoId = projeto.GetProperty("id").GetInt32()
        })).Content.ReadFromJsonAsync<System.Text.Json.JsonElement>();
        var id = chamado.GetProperty("id").GetInt32();
        await cliente.PostAsJsonAsync($"/api/chamados/{id}/iniciar-atendimento", new { analistaId = analista.GetProperty("id").GetInt32() });

        foreach (var pagina in new[] { $"/Chamados/Detalhes/{id}", "/Painel", "/Analistas", "/Projetos", "/Chamados" })
        {
            var bruto = await (await cliente.GetAsync(pagina)).Content.ReadAsStringAsync();
            Assert.DoesNotContain(Script, bruto);
        }

        var detalhes = await (await cliente.GetAsync($"/Chamados/Detalhes/{id}")).Content.ReadAsStringAsync();
        Assert.Contains("&lt;script&gt;", detalhes);
    }

    [Fact]
    public async Task AnalistasEProjetos_CriarPelaTela_AparecemNaLista()
    {
        using var fabrica = new FabricaDeTestes();
        var cliente = NovoCliente(fabrica);

        var analista = await Enviar(cliente, "/Analistas/Criar", "/Analistas/Criar", new() { ["Nome"] = "Analista da Tela", ["Equipe"] = "Suporte N2" });
        var projeto = await Enviar(cliente, "/Projetos/Criar", "/Projetos/Criar", new() { ["Nome"] = "Projeto da Tela" });
        var semNome = await Enviar(cliente, "/Analistas/Criar", "/Analistas/Criar", new() { ["Nome"] = "" });

        Assert.Equal(HttpStatusCode.Redirect, analista.StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, projeto.StatusCode);
        Assert.Contains("Analista da Tela", await LerHtml(await cliente.GetAsync("/Analistas")));
        Assert.Contains("Projeto da Tela", await LerHtml(await cliente.GetAsync("/Projetos")));
        Assert.Equal(HttpStatusCode.OK, semNome.StatusCode);
        Assert.Contains(Mensagens.NomeDoAnalistaObrigatorio, await LerHtml(semNome));
    }

    [Fact]
    public async Task Projeto_Concluido_SaiDoSelectDeNovoChamado()
    {
        using var fabrica = new FabricaDeTestes();
        var cliente = NovoCliente(fabrica);

        var resposta = await Enviar(cliente, $"/Projetos/DefinirAtivo/{DadosIniciais.ProjetoVpn}", "/Projetos",
            new() { ["ativo"] = "false" });

        Assert.Equal(HttpStatusCode.Redirect, resposta.StatusCode);
        var criar = await LerHtml(await cliente.GetAsync("/Chamados/Criar"));
        Assert.DoesNotContain("Acesso remoto (VPN)", criar);
        Assert.Contains("Migração de e-mail", criar);
    }
}
