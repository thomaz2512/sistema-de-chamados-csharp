using Chamados.Dominio;
using Chamados.Web.Dados;
using Chamados.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace Chamados.Web.Controllers;

// MVC em poucas palavras:
// - Model: os dados e as regras (Chamado, Solicitante, AppDbContext e os ViewModels).
// - View: o HTML que o usuário vê (arquivos .cshtml em Views/Chamados).
// - Controller: recebe o clique (a requisição), conversa com o Model e escolhe a View.
//
// Diferença para o ChamadosApiController: aquele herda de ControllerBase e devolve JSON;
// este herda de Controller (que tem View(), TempData etc.) e devolve páginas HTML.
// No Laravel seria um controller que termina com "return view('chamados.index', ...)".
//
// Rota: usa a rota padrão do Program.cs, "{controller}/{action}/{id?}".
// Ex.: /Chamados/Detalhes/5 chama Detalhes(5) desta classe.
//
// O caminho de um clique (ex.: botão "Salvar" na tela de edição):
// 1. O navegador envia POST /Chamados/Editar/5 com os campos do <form>.
// 2. O MVC encontra esta classe e a action Editar(int id, ChamadoFormulario formulario),
//    preenche o ViewModel com os campos (model binding) e roda as validações ([Required]...).
// 3. A action busca o chamado pelo AppDbContext (o EF faz o SELECT no SQLite),
//    chama chamado.Editar(...) (regra do domínio) e SaveChangesAsync (o EF faz o UPDATE).
// 4. Deu certo: redireciona para Detalhes (PRG, veja abaixo). O navegador faz um GET,
//    a action Detalhes lê de novo do banco e a View monta o HTML com os dados.
//    Deu erro: devolve a mesma View com a mensagem, sem redirecionar.
public class ChamadosController : Controller
{
    // Chave do TempData para a mensagem verde de sucesso (lida no _Layout).
    public const string ChaveSucesso = "Sucesso";
    // Chave do TempData para a mensagem vermelha de erro (lida no _Layout).
    public const string ChaveErro = "Erro";
    // Chave do ViewData com o momento usado para calcular o SLA da página (lida no _EtiquetaSla).
    public const string ChaveAgora = "Agora";

    private readonly AppDbContext _banco;

    public ChamadosController(AppDbContext banco)
    {
        _banco = banco;
    }

    // GET /Chamados, /Chamados?situacao=EmAndamento ou /Chamados?projetoId=2
    // O filtro chega pela query string (o que vem depois do "?" no endereço).
    public async Task<IActionResult> Index(string? situacao, int? projetoId)
    {
        // Include: traz o solicitante junto (vira um JOIN no SQL), para mostrar o nome na lista.
        var consulta = _banco.Chamados.Include(c => c.Solicitante).AsQueryable();
        var lista = new ListaDeChamados { Agora = DateTime.Now };

        if (!string.IsNullOrEmpty(situacao))
        {
            // Mesma regra da API: aceita "EmAndamento" ou "emandamento", recusa números.
            if (LeitorDeEnum.TentarLer<Situacao>(situacao, out var situacaoEscolhida))
            {
                // Where vira "WHERE Situacao = @p" com parâmetro, sem risco de SQL injection.
                consulta = consulta.Where(c => c.Situacao == situacaoEscolhida);
                lista.SituacaoEscolhida = situacaoEscolhida;
            }
            else
            {
                ViewData[ChaveErro] = TextosDaTela.SituacaoInvalida;
            }
        }

        if (projetoId is not null)
        {
            // Projeto que não existe só devolve a lista vazia (como um WHERE sem resultado).
            consulta = consulta.Where(c => c.ProjetoId == projetoId);
            lista.ProjetoEscolhido = projetoId;
        }

        lista.Projetos = await _banco.Projetos
            .OrderBy(p => p.Nome)
            .Select(p => new SelectListItem(p.Nome, p.Id.ToString(), p.Id == projetoId))
            .ToListAsync();
        lista.Chamados = await consulta.OrderByDescending(c => c.Id).ToListAsync();
        // View() sem nome usa Views/Chamados/Index.cshtml (nome do controller + nome da action).
        return View(lista);
    }

    // GET /Chamados/Detalhes/5
    public async Task<IActionResult> Detalhes(int id)
    {
        var chamado = await BuscarCompleto(id);
        if (chamado is null)
        {
            // 404: o Id não existe.
            return NotFound();
        }

        return View(chamado);
    }

    // GET /Chamados/Criar: mostra o formulário vazio.
    public async Task<IActionResult> Criar()
    {
        var formulario = new ChamadoFormulario();
        await PreencherListas(formulario);
        return View(formulario);
    }

    // POST /Chamados/Criar: recebe o formulário.
    //
    // [ValidateAntiForgeryToken]: o <form> do Razor leva um campo escondido
    // __RequestVerificationToken, e o navegador guarda um cookie que combina com ele.
    // Sem os dois, o POST é recusado (400). Isso impede que outro site faça o
    // navegador do usuário enviar este formulário sem ele saber (ataque CSRF).
    // No Laravel é o @csrf dentro do formulário.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Criar(ChamadoFormulario formulario)
    {
        // O servidor confere de novo, mesmo que o navegador já tenha validado:
        // a validação no navegador pode ser desligada por quem envia o formulário.
        if (formulario.SolicitanteId is not null
            && !await _banco.Solicitantes.AnyAsync(s => s.Id == formulario.SolicitanteId))
        {
            ModelState.AddModelError(nameof(formulario.SolicitanteId), TextosDaTela.SolicitanteInexistente);
        }

        await ConferirProjeto(formulario);

        if (!ModelState.IsValid)
        {
            await PreencherListas(formulario);
            return View(formulario);
        }

        try
        {
            var chamado = new Chamado(formulario.Titulo!, formulario.Descricao, formulario.PrioridadeEscolhida(),
                formulario.SolicitanteId!.Value, formulario.ProjetoId);
            _banco.Chamados.Add(chamado);
            await _banco.SaveChangesAsync();

            // PRG (Post/Redirect/Get): depois de um POST que deu certo, redirecionamos
            // para uma página GET. Se o usuário apertar F5, o navegador repete só o GET,
            // e não cria o chamado de novo.
            // TempData guarda a mensagem até a próxima requisição (a do redirecionamento).
            TempData[ChaveSucesso] = TextosDaTela.ChamadoCriado;
            return RedirectToAction(nameof(Detalhes), new { id = chamado.Id });
        }
        catch (RegraDeNegocioException ex)
        {
            // Chave "" = erro geral do formulário (aparece no resumo de erros).
            ModelState.AddModelError(string.Empty, ex.Message);
            await PreencherListas(formulario);
            return View(formulario);
        }
    }

    // GET /Chamados/Editar/5
    public async Task<IActionResult> Editar(int id)
    {
        var chamado = await BuscarComSolicitante(id);
        if (chamado is null)
        {
            return NotFound();
        }

        var formulario = ParaFormulario(chamado);
        await PreencherProjetos(formulario);
        if (chamado.EstaEncerrado)
        {
            // Já avisa ao abrir a tela, antes de o usuário tentar salvar.
            ModelState.AddModelError(string.Empty, Mensagens.ChamadoEncerradoNaoPodeSerEditado);
        }

        return View(formulario);
    }

    // POST /Chamados/Editar/5
    //
    // [FromRoute]: o id vem SÓ da URL. Sem isso, o MVC procura "id" primeiro nos campos
    // do formulário e depois na rota; um campo "Id=2" no corpo trocaria o chamado editado
    // (overposting). O [BindNever] em ChamadoFormulario.Id fecha a mesma porta no ViewModel.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Editar([FromRoute] int id, ChamadoFormulario formulario)
    {
        var chamado = await BuscarComSolicitante(id);
        if (chamado is null)
        {
            return NotFound();
        }

        // Na edição o solicitante não muda, então esse campo não é validado.
        ModelState.Remove(nameof(formulario.SolicitanteId));
        CompletarParaMostrar(formulario, chamado);
        await ConferirProjeto(formulario);
        await PreencherProjetos(formulario);

        if (!ModelState.IsValid)
        {
            return View(formulario);
        }

        try
        {
            // A regra "encerrado não pode ser editado" fica no domínio: Editar() lança a exceção.
            chamado.Editar(formulario.Titulo!, formulario.Descricao, formulario.PrioridadeEscolhida(), formulario.ProjetoId);
            await _banco.SaveChangesAsync();
            TempData[ChaveSucesso] = TextosDaTela.ChamadoAlterado;
            return RedirectToAction(nameof(Detalhes), new { id });
        }
        catch (RegraDeNegocioException ex)
        {
            // Mostra a mensagem da regra na própria tela, com os dados que o usuário digitou.
            ModelState.AddModelError(string.Empty, ex.Message);
            return View(formulario);
        }
    }

    // GET /Chamados/Encerrar/5: página de confirmação, com o campo da solução.
    // Encerrar muda dados, então nunca acontece num GET (um link ou robô poderia disparar).
    public async Task<IActionResult> Encerrar(int id)
    {
        var chamado = await BuscarComSolicitante(id);
        if (chamado is null)
        {
            return NotFound();
        }

        // Já vem escolhido o analista atual (quem iniciou o atendimento), se houver.
        var formulario = new EncerramentoFormulario { Chamado = chamado, AnalistaId = chamado.AnalistaId };
        formulario.Analistas = await ListarAnalistas();
        return View(formulario);
    }

    // POST /Chamados/Encerrar/5: encerra de verdade, gravando a solução digitada.
    // ActionName: o C# não deixa dois métodos com o mesmo nome e os mesmos parâmetros,
    // então o método se chama ConfirmarEncerramento, mas a rota continua /Chamados/Encerrar/5.
    // [FromRoute]: o id vem só da URL (mesmo motivo do Editar).
    [HttpPost]
    [ActionName(nameof(Encerrar))]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ConfirmarEncerramento([FromRoute] int id, EncerramentoFormulario formulario)
    {
        var chamado = await BuscarComSolicitante(id);
        if (chamado is null)
        {
            return NotFound();
        }

        // O chamado sempre vem do banco, nunca do formulário.
        formulario.Chamado = chamado;
        formulario.Analistas = await ListarAnalistas();

        // Analista que não existe (POST montado na mão): erro no campo, em vez do erro 500 da chave estrangeira.
        if (formulario.AnalistaId is not null && !await AnalistaExiste(formulario.AnalistaId.Value))
        {
            ModelState.AddModelError(nameof(formulario.AnalistaId), TextosDaTela.AnalistaInexistente);
        }

        // Solução ou analista faltando: volta para a mesma tela com o erro e o texto digitado.
        // Se o chamado já está encerrado, segue para o domínio, que avisa "já encerrado".
        if (!ModelState.IsValid && !chamado.EstaEncerrado)
        {
            return View(formulario);
        }

        try
        {
            // "?? 0": se o chamado já está encerrado, o formulário pode vir vazio;
            // o domínio confere "já encerrado" antes e responde com a mensagem certa.
            chamado.Encerrar(formulario.Solucao!, formulario.AnalistaId ?? 0);
            await _banco.SaveChangesAsync();
            TempData[ChaveSucesso] = TextosDaTela.ChamadoEncerrado;
            return RedirectToAction(nameof(Detalhes), new { id });
        }
        catch (RegraDeNegocioException ex)
        {
            // Já encerrado: volta para Detalhes com a mensagem (PRG), como antes.
            if (chamado.EstaEncerrado)
            {
                TempData[ChaveErro] = ex.Message;
                return RedirectToAction(nameof(Detalhes), new { id });
            }

            // Solução recusada pelo domínio (ex.: só espaços além do mínimo): erro no campo.
            ModelState.AddModelError(nameof(formulario.Solucao), ex.Message);
            return View(formulario);
        }
    }

    // GET /Chamados/IniciarAtendimento/5: página pequena para escolher o analista.
    // Antes era um botão direto no Detalhes; agora o analista é obrigatório, então virou formulário.
    public async Task<IActionResult> IniciarAtendimento(int id)
    {
        var chamado = await BuscarComSolicitante(id);
        if (chamado is null)
        {
            return NotFound();
        }

        return View(new AtendimentoFormulario { Chamado = chamado, Analistas = await ListarAnalistas() });
    }

    // POST /Chamados/IniciarAtendimento/5 (Aberto -> EmAndamento, com o analista escolhido).
    // [FromRoute]: mesmo motivo do Editar (o id vem só da URL).
    [HttpPost]
    [ActionName(nameof(IniciarAtendimento))]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ConfirmarInicioDoAtendimento([FromRoute] int id, AtendimentoFormulario formulario)
    {
        var chamado = await BuscarComSolicitante(id);
        if (chamado is null)
        {
            return NotFound();
        }

        formulario.Chamado = chamado;
        formulario.Analistas = await ListarAnalistas();

        if (formulario.AnalistaId is not null && !await AnalistaExiste(formulario.AnalistaId.Value))
        {
            ModelState.AddModelError(nameof(formulario.AnalistaId), TextosDaTela.AnalistaInexistente);
        }

        // Se o chamado já não está Aberto, segue para o domínio, que explica o motivo.
        if (!ModelState.IsValid && chamado.Situacao == Situacao.Aberto)
        {
            return View(formulario);
        }

        try
        {
            chamado.IniciarAtendimento(formulario.AnalistaId ?? 0);
            await _banco.SaveChangesAsync();
            TempData[ChaveSucesso] = TextosDaTela.AtendimentoIniciado;
        }
        catch (RegraDeNegocioException ex)
        {
            // Já em andamento ou encerrado: volta para Detalhes com a mensagem (PRG).
            TempData[ChaveErro] = ex.Message;
        }

        return RedirectToAction(nameof(Detalhes), new { id });
    }

    private Task<Chamado?> BuscarComSolicitante(int id)
    {
        return _banco.Chamados.Include(c => c.Solicitante).FirstOrDefaultAsync(c => c.Id == id);
    }

    // Para o Detalhes: solicitante, analista e projeto juntos.
    private Task<Chamado?> BuscarCompleto(int id)
    {
        return _banco.Chamados
            .Include(c => c.Solicitante)
            .Include(c => c.Analista)
            .Include(c => c.Projeto)
            .FirstOrDefaultAsync(c => c.Id == id);
    }

    private Task<bool> AnalistaExiste(int analistaId)
    {
        return _banco.Analistas.AnyAsync(a => a.Id == analistaId);
    }

    // Opções do <select> de analista: "Nome (Equipe)", em ordem alfabética.
    private Task<List<SelectListItem>> ListarAnalistas()
    {
        return _banco.Analistas
            .OrderBy(a => a.Nome)
            .Select(a => new SelectListItem(a.Equipe == null ? a.Nome : a.Nome + " (" + a.Equipe + ")", a.Id.ToString()))
            .ToListAsync();
    }

    // Projeto é opcional; se veio, precisa existir.
    private async Task ConferirProjeto(ChamadoFormulario formulario)
    {
        if (formulario.ProjetoId is not null && !await _banco.Projetos.AnyAsync(p => p.Id == formulario.ProjetoId))
        {
            ModelState.AddModelError(nameof(formulario.ProjetoId), TextosDaTela.ProjetoInexistente);
        }
    }

    // Converte a entidade no ViewModel do formulário (o caminho de volta, do banco para a tela).
    private static ChamadoFormulario ParaFormulario(Chamado chamado)
    {
        var formulario = new ChamadoFormulario
        {
            Titulo = chamado.Titulo,
            Descricao = chamado.Descricao,
            Prioridade = chamado.Prioridade.ToString(),
            SolicitanteId = chamado.SolicitanteId,
            ProjetoId = chamado.ProjetoId
        };
        CompletarParaMostrar(formulario, chamado);
        return formulario;
    }

    // Campos que só aparecem na tela e não vêm do formulário: sempre lidos do banco.
    private static void CompletarParaMostrar(ChamadoFormulario formulario, Chamado chamado)
    {
        formulario.Id = chamado.Id;
        formulario.NomeDoSolicitante = chamado.Solicitante?.Nome ?? string.Empty;
        formulario.EstaEncerrado = chamado.EstaEncerrado;
    }

    // Opções dos <select> de solicitante e de projeto, em ordem alfabética.
    private async Task PreencherListas(ChamadoFormulario formulario)
    {
        formulario.Solicitantes = await _banco.Solicitantes
            .OrderBy(s => s.Nome)
            .Select(s => new SelectListItem(s.Nome + " (" + s.Setor + ")", s.Id.ToString()))
            .ToListAsync();
        await PreencherProjetos(formulario);
    }

    // Só projetos ativos, mais o projeto atual do chamado (mesmo que já concluído),
    // para a edição não tirar o chamado do projeto sem o usuário perceber.
    private async Task PreencherProjetos(ChamadoFormulario formulario)
    {
        formulario.Projetos = await _banco.Projetos
            .Where(p => p.Ativo || p.Id == formulario.ProjetoId)
            .OrderBy(p => p.Nome)
            .Select(p => new SelectListItem(p.Nome, p.Id.ToString()))
            .ToListAsync();
    }
}
