using System.Text.Json.Serialization;
using Chamados.Web.Controllers.Api;
using Chamados.Web.Dados;
using Chamados.Web.ViewModels;
using Microsoft.EntityFrameworkCore;

// Argumento opcional: dotnet run --project src/Chamados.Web -- --carregar-exemplos
// Carrega os chamados de exemplo (Dados/DadosDeExemplo.cs) e segue rodando o app normalmente.
// Ele é tirado da lista antes do CreateBuilder porque o ASP.NET Core leria "--algo" como
// configuração e esperaria um valor depois dele.
const string ArgumentoCarregarExemplos = "--carregar-exemplos";
var carregarExemplos = args.Contains(ArgumentoCarregarExemplos);
args = args.Where(a => a != ArgumentoCarregarExemplos).ToArray();

var builder = WebApplication.CreateBuilder(args);

// Registra os serviços (injeção de dependência).
// AddJsonOptions: os enums (Prioridade, Situacao) saem e entram no JSON como texto
// ("Alta", "Encerrado") em vez de número (2), que é mais fácil de ler.
// ModelBindingMessageProvider: troca as mensagens em inglês de quando o valor enviado
// nem consegue ser convertido (ex.: "abc" num campo de número) pelas de TextosDaTela.
builder.Services.AddControllersWithViews(opcoes =>
    {
        var mensagens = opcoes.ModelBindingMessageProvider;
        mensagens.SetAttemptedValueIsInvalidAccessor((valor, campo) => string.Format(TextosDaTela.ValorInvalido, valor, campo));
        mensagens.SetValueMustNotBeNullAccessor(campo => string.Format(TextosDaTela.ValorObrigatorio, campo));
        mensagens.SetNonPropertyAttemptedValueIsInvalidAccessor(valor => string.Format(TextosDaTela.ValorInvalidoSemCampo, valor));
        mensagens.SetUnknownValueIsInvalidAccessor(campo => string.Format(TextosDaTela.CampoInvalido, campo));
        mensagens.SetNonPropertyUnknownValueIsInvalidAccessor(() => TextosDaTela.CampoInvalidoSemNome);
        mensagens.SetValueIsInvalidAccessor(valor => string.Format(TextosDaTela.ValorInvalidoSemCampo, valor));
        mensagens.SetValueMustBeANumberAccessor(campo => string.Format(TextosDaTela.CampoDeveSerNumero, campo));
        mensagens.SetNonPropertyValueMustBeANumberAccessor(() => TextosDaTela.CampoSemNomeDeveSerNumero);
        mensagens.SetMissingKeyOrValueAccessor(() => TextosDaTela.CampoInvalidoSemNome);
    })
    .AddJsonOptions(opcoes => opcoes.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

// Banco: o AppDbContext usa SQLite, com a connection string "Chamados" do appsettings.json.
// AddDbContext cria um AppDbContext novo para cada requisição (tempo de vida "scoped").
// Com SQL Server seria: options.UseSqlServer(builder.Configuration.GetConnectionString("Chamados")).
builder.Services.AddDbContext<AppDbContext>(opcoes =>
    opcoes.UseSqlite(builder.Configuration.GetConnectionString("Chamados")));

// ProblemDetails: formato JSON padrão para erros (status, title, detail), sem stack trace.
// No erro 500, trocamos o texto padrão (em inglês) por uma mensagem em português.
builder.Services.AddProblemDetails(opcoes => opcoes.CustomizeProblemDetails = contexto =>
{
    if (contexto.ProblemDetails.Status != StatusCodes.Status500InternalServerError)
    {
        return;
    }

    contexto.ProblemDetails.Title = MensagensDaApi.ErroInesperado;
});

var app = builder.Build();

// Aplica as migrations pendentes ao iniciar: cria o arquivo chamados.db e as tabelas
// se ainda não existirem. Assim ninguém esquece o "dotnet ef database update".
// Bom para um projeto de estudo; em empresa, costuma-se aplicar migrations num passo separado do deploy.
using (var escopo = app.Services.CreateScope())
{
    var banco = escopo.ServiceProvider.GetRequiredService<AppDbContext>();
    banco.Database.Migrate();

    if (carregarExemplos)
    {
        // Rodar de novo não duplica: DadosDeExemplo confere se a carga já foi feita.
        var inseridos = DadosDeExemplo.Carregar(banco, DateTime.Now);
        app.Logger.LogInformation("Chamados de exemplo inseridos: {Quantidade} (0 = já estavam carregados).", inseridos);
    }
}

// Configura o caminho que cada requisição HTTP percorre (pipeline).
// Rotas api/: erro inesperado vira 500 em ProblemDetails, sem stack trace para o cliente
// (o erro completo continua no log do servidor).
app.UseWhen(
    contexto => contexto.Request.Path.StartsWithSegments("/api"),
    api => api.UseExceptionHandler());

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // HSTS avisa o navegador para usar só HTTPS. O padrão é 30 dias; em produção
    // costuma-se aumentar (veja https://aka.ms/aspnetcore-hsts).
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthorization();

app.MapStaticAssets();

// Rota das telas MVC: /Chamados/Detalhes/5 -> ChamadosController.Detalhes(5).
// Sem nada no endereço ("/"), abre ChamadosController.Index, a lista de chamados.
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Chamados}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();

// Deixa a classe Program visível para os testes de integração (WebApplicationFactory<Program>).
public partial class Program
{
}
