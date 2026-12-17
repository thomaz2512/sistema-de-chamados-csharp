using Chamados.Dominio;
using Chamados.Web.Dados;
using Chamados.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Chamados.Web.Controllers;

// GET /Painel ou /Painel?dias=30: números dos chamados para apresentar numa reunião.
// Só lê o banco (nenhum POST aqui).
//
// Onde cada conta é feita:
// - Contagens simples e agrupamentos (COUNT, GROUP BY) são feitos pelo banco: o EF traduz o LINQ
//   em SQL com parâmetros, e só os números voltam para o C#.
// - O que depende do SLA (atrasado, vence em breve, no prazo) usa Chamado.SituacaoSla, que é
//   C# e não vira SQL. Para isso trazemos para a memória só os chamados não encerrados e os
//   encerrados no período. A base é pequena (centenas de chamados), então isso é rápido;
//   numa base enorme, valeria gravar o prazo numa coluna e filtrar no próprio banco.
public class PainelController : Controller
{
    public const int PeriodoPadrao = 7; // reunião semanal
    public static readonly IReadOnlyList<int> PeriodosPermitidos = new[] { 7, 30, 90 };

    private readonly AppDbContext _banco;

    public PainelController(AppDbContext banco)
    {
        _banco = banco;
    }

    public async Task<IActionResult> Index(int? dias)
    {
        // Valor fora da lista (ou nenhum) volta para o padrão, sem erro.
        var periodo = dias is int escolhido && PeriodosPermitidos.Contains(escolhido) ? escolhido : PeriodoPadrao;
        var agora = DateTime.Now;
        var inicio = agora.AddDays(-periodo);

        // --- No banco (SELECT COUNT(*) ... WHERE ..., com parâmetros) ---
        var painel = new PainelDeChamados
        {
            Dias = periodo,
            Inicio = inicio,
            GeradoEm = agora,
            PeriodosPermitidos = PeriodosPermitidos,
            AbertosAgora = await _banco.Chamados.CountAsync(c => c.Situacao == Situacao.Aberto),
            EmAndamentoAgora = await _banco.Chamados.CountAsync(c => c.Situacao == Situacao.EmAndamento),
            AbertosNoPeriodo = await _banco.Chamados.CountAsync(c => c.DataAbertura >= inicio)
        };

        // GROUP BY no banco: setor do solicitante x quantidade de chamados não encerrados.
        var porSetor = await _banco.Chamados
            .Where(c => c.Situacao != Situacao.Encerrado)
            .GroupBy(c => c.Solicitante!.Setor)
            .Select(g => new LinhaDoSetor(g.Key, g.Count()))
            .ToListAsync();
        painel.AbertosPorSetor = porSetor.OrderByDescending(s => s.Abertos).ThenBy(s => s.Setor).ToList();

        // Totais por projeto (abertos e encerrados), também com GROUP BY no banco.
        var totaisPorProjeto = await _banco.Chamados
            .Where(c => c.ProjetoId != null)
            .GroupBy(c => c.ProjetoId)
            .Select(g => new
            {
                ProjetoId = g.Key!.Value,
                Abertos = g.Count(c => c.Situacao != Situacao.Encerrado),
                Encerrados = g.Count(c => c.Situacao == Situacao.Encerrado)
            })
            .ToListAsync();

        // --- Em memória (precisa do SLA calculado em C#) ---
        var naoEncerrados = await _banco.Chamados
            .Include(c => c.Analista)
            .Where(c => c.Situacao != Situacao.Encerrado)
            .ToListAsync();
        var encerradosNoPeriodo = await _banco.Chamados
            .Where(c => c.Situacao == Situacao.Encerrado && c.DataEncerramento >= inicio)
            .ToListAsync();
        var analistas = await _banco.Analistas.ToListAsync();
        var projetos = await _banco.Projetos.ToListAsync();

        bool NoPrazo(Chamado c) => c.SituacaoSla(agora) == SituacaoDoSla.CumpridoNoPrazo;
        bool Atrasado(Chamado c) => c.SituacaoSla(agora) == SituacaoDoSla.Atrasado;

        painel.EncerradosNoPeriodo = encerradosNoPeriodo.Count;
        painel.EncerradosNoPrazoNoPeriodo = encerradosNoPeriodo.Count(NoPrazo);
        painel.AtrasadosAgora = naoEncerrados.Count(Atrasado);
        painel.VencemEm24Horas = naoEncerrados.Count(c => c.SituacaoSla(agora) == SituacaoDoSla.VenceEmBreve);

        // (b) SLA por prioridade: uma linha para cada valor do enum, mesmo sem chamados.
        painel.SlaPorPrioridade = Enum.GetValues<Prioridade>()
            .OrderByDescending(p => p)
            .Select(p => new SlaDaPrioridade(
                p,
                Sla.DiasDePrazo(p),
                encerradosNoPeriodo.Count(c => c.Prioridade == p),
                encerradosNoPeriodo.Count(c => c.Prioridade == p && NoPrazo(c)),
                naoEncerrados.Count(c => c.Prioridade == p && Atrasado(c))))
            .ToList();

        // (c) Analistas: todos aparecem (inclusive quem não encerrou nada), ordenados por encerrados.
        var linhasDosAnalistas = analistas
            .Select(a => MontarLinhaDoAnalista(a.Nome, a.Equipe,
                encerradosNoPeriodo.Where(c => c.AnalistaId == a.Id).ToList(),
                naoEncerrados.Count(c => c.AnalistaId == a.Id && c.Situacao == Situacao.EmAndamento),
                NoPrazo))
            .ToList();
        // Chamados encerrados antes do cadastro de analistas: linha separada, para a soma bater.
        var semAnalista = encerradosNoPeriodo.Where(c => c.AnalistaId == null).ToList();
        if (semAnalista.Count > 0)
        {
            linhasDosAnalistas.Add(MontarLinhaDoAnalista(TextosDaTela.SemAnalista, null, semAnalista, 0, NoPrazo));
        }

        painel.Analistas = linhasDosAnalistas
            .OrderByDescending(l => l.Encerrados)
            .ThenBy(l => l.Nome)
            .ToList();

        // (d) Projetos que ainda têm chamados abertos (não encerrados).
        painel.Projetos = totaisPorProjeto
            .Where(t => t.Abertos > 0)
            .Join(projetos, t => t.ProjetoId, p => p.Id, (t, p) => new LinhaDoProjeto(
                p.Id, p.Nome, t.Abertos, t.Encerrados,
                naoEncerrados.Count(c => c.ProjetoId == p.Id && Atrasado(c))))
            .OrderByDescending(l => l.Abertos)
            .ThenBy(l => l.Nome)
            .ToList();

        // (e) Para discutir: atrasados (os mais atrasados primeiro) e os que vencem nas próximas 24 h.
        painel.ParaDiscutir = naoEncerrados
            .Select(c => new ChamadoParaDiscutir(c, c.SituacaoSla(agora), c.Atraso(agora).TotalDays))
            .Where(p => p.SituacaoSla is SituacaoDoSla.Atrasado or SituacaoDoSla.VenceEmBreve)
            .OrderBy(p => p.Chamado.PrazoSla)
            .ToList();

        return View(painel);
    }

    private static LinhaDoAnalista MontarLinhaDoAnalista(string nome, string? equipe, List<Chamado> encerrados,
        int emAtendimento, Func<Chamado, bool> noPrazo)
    {
        double? tempoMedio = encerrados.Count == 0
            ? null
            : encerrados.Average(c => c.TempoDeResolucao!.Value.TotalDays);
        return new LinhaDoAnalista(nome, equipe, encerrados.Count, encerrados.Count(noPrazo), tempoMedio, emAtendimento);
    }
}
