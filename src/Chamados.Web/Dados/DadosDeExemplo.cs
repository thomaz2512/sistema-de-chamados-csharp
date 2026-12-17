using Chamados.Dominio;
using Microsoft.EntityFrameworkCore;

namespace Chamados.Web.Dados;

// Chamados de exemplo para o painel (/Painel) ter o que mostrar numa reunião.
// Só roda quando o João pede: dotnet run --project src/Chamados.Web -- --carregar-exemplos
//
// Por que não HasData, como em DadosIniciais?
// - HasData grava Ids fixos dentro da migration; se o João já criou o chamado 4, 5, 6...
//   os Ids do exemplo bateriam com os dele. Aqui o banco gera os Ids (como num cadastro normal).
// - HasData precisa de datas fixas; aqui as datas são relativas a "agora", então o painel
//   sempre tem chamados das últimas semanas, não importa o dia em que a carga rodar.
//
// Nada é sorteado (sem Random): o mesmo "agora" gera sempre os mesmos chamados,
// o que deixa a carga previsível e fácil de testar.
public static class DadosDeExemplo
{
    // Solicitantes inventados só para os exemplos. Eles também servem de "marca":
    // se o primeiro já existe no banco, a carga já rodou e não roda de novo (idempotente).
    private static readonly (string Nome, string Setor)[] Solicitantes =
    {
        ("Beatriz Nogueira", "Financeiro"),
        ("Rafael Teixeira", "Comercial"),
        ("Juliana Prado", "Recursos Humanos"),
        ("Otávio Ramos", "Logística"),
        ("Fernanda Castro", "Jurídico"),
        ("Gustavo Pires", "Compras"),
        ("Larissa Moura", "Marketing"),
        ("Henrique Dias", "Financeiro")
    };

    // Um "tema" de chamado: título, descrição, solução coerente, prioridade e projeto (ou null).
    private record Tema(string Titulo, string Descricao, string Solucao, Prioridade Prioridade, int? ProjetoId);

    private static readonly Tema[] Temas =
    {
        new("Impressora nova não aparece na rede", "A impressora trocada ontem não aparece na lista do Windows.",
            "Cadastrei a impressora nova no servidor de impressão e instalei o driver na máquina.", Prioridade.Media, DadosIniciais.ProjetoImpressoras),
        new("Impressora imprimindo manchado", "As folhas saem com listras cinzas.",
            "Troquei o toner e fiz a limpeza do cilindro; a página de teste saiu limpa.", Prioridade.Baixa, DadosIniciais.ProjetoImpressoras),
        new("E-mail não sincroniza no celular", "Depois da migração, o celular parou de receber e-mails.",
            "Removi a conta antiga do celular e configurei de novo com o servidor novo.", Prioridade.Media, DadosIniciais.ProjetoEmail),
        new("Pasta de e-mails sumiu após migração", "A pasta 'Clientes' não aparece no e-mail novo.",
            "A pasta estava no arquivo local; importei o arquivo para a caixa nova.", Prioridade.Alta, DadosIniciais.ProjetoEmail),
        new("Notebook novo sem programas do Financeiro", "Recebi o notebook, mas falta o sistema de planilhas.",
            "Instalei os programas da lista padrão do Financeiro e testei com o usuário.", Prioridade.Media, DadosIniciais.ProjetoNotebooks),
        new("Notebook novo não conecta no Wi-Fi", "O notebook entregue hoje não encontra a rede da empresa.",
            "Instalei o certificado da rede sem fio e conectei o notebook.", Prioridade.Alta, DadosIniciais.ProjetoNotebooks),
        new("VPN cai a cada poucos minutos", "Trabalhando de casa, a VPN desconecta sozinha.",
            "Atualizei o cliente de VPN e ajustei o tempo de inatividade no perfil.", Prioridade.Alta, DadosIniciais.ProjetoVpn),
        new("Pedido de acesso à VPN", "Preciso de acesso remoto para trabalhar de casa às sextas.",
            "Liberei o usuário no grupo da VPN e enviei o passo a passo de instalação.", Prioridade.Baixa, DadosIniciais.ProjetoVpn),
        new("Senha expirada", "Não consigo entrar no computador, diz que a senha expirou.",
            "Redefini a senha com o usuário presente e pedi a troca no primeiro acesso.", Prioridade.Alta, null),
        new("Mouse sem fio parou", "O mouse não responde, já troquei a pilha.",
            "Troquei o receptor USB por um novo e testei o mouse.", Prioridade.Baixa, null),
        new("Sistema de vendas lento", "Telas do sistema de vendas demoram mais de um minuto.",
            "Limpei o cache do navegador e ajustei o proxy; as telas voltaram a abrir rápido.", Prioridade.Media, null),
        new("Instalar leitor de PDF", "Preciso abrir arquivos PDF de fornecedores.",
            "Instalei o leitor de PDF pela central de software e abri um arquivo de teste.", Prioridade.Baixa, null),
        new("Monitor piscando", "O monitor pisca e apaga de vez em quando.",
            "Troquei o cabo de vídeo, que estava com mau contato.", Prioridade.Media, null),
        new("Sem acesso à pasta compartilhada", "A pasta do setor diz 'acesso negado'.",
            "Incluí o usuário no grupo de acesso da pasta do setor.", Prioridade.Alta, null),
        new("Teclado com teclas falhando", "As teclas A e S não funcionam sempre.",
            "Substituí o teclado por um novo do estoque.", Prioridade.Baixa, null),
        new("Certificado digital não reconhecido", "O sistema do banco não encontra o certificado.",
            "Reinstalei o driver do leitor de cartão e importei a cadeia do certificado.", Prioridade.Media, null)
    };

    // Analistas do seed, em rodízio. Rodrigo (5) fica de fora de propósito:
    // assim o painel e o LEFT JOIN do sql/consultas.sql mostram um analista sem chamados.
    private static readonly int[] Analistas =
    {
        DadosIniciais.AnalistaPaula, DadosIniciais.AnalistaDiego, DadosIniciais.AnalistaSofia, DadosIniciais.AnalistaTiago
    };

    // Quanto do prazo do SLA cada encerramento usou: abaixo de 1 = no prazo; acima de 1 = com atraso.
    private static readonly double[] FracoesDoPrazo = { 0.2, 0.6, 0.9, 1.4, 0.4, 2.0, 0.7 };

    private const int RepeticoesDeCadaTema = 3;
    private const int DiasDeHistorico = 42; // ~6 semanas
    private const int DiasConsideradosRecentes = 6;

    // Entre os antigos, de 11 em 11 um fica aberto e outro em andamento (os "esquecidos", que viram atrasados).
    // 11 não é múltiplo de 4 (analistas) nem de 16 (temas), então esses casos caem em analistas e temas variados.
    private const int CicloDosAntigos = 11;
    private const int PosicaoDoAntigoAberto = 5;
    private const int PosicaoDoAntigoEmAndamento = 8;

    // Insere os exemplos e devolve quantos chamados entraram (0 se a carga já tinha rodado).
    // "agora" vem de fora pelo mesmo motivo do Chamado.SituacaoSla: o teste escolhe a data.
    public static int Carregar(AppDbContext banco, DateTime agora)
    {
        var marca = Solicitantes[0].Nome;
        if (banco.Solicitantes.Any(s => s.Nome == marca))
        {
            return 0;
        }

        var solicitantes = Solicitantes.Select(s => new Solicitante(s.Nome, s.Setor)).ToList();
        banco.Solicitantes.AddRange(solicitantes);

        var total = Temas.Length * RepeticoesDeCadaTema;
        for (var i = 0; i < total; i++)
        {
            var tema = Temas[i % Temas.Length];
            var solicitante = solicitantes[i % solicitantes.Count];
            var analistaId = Analistas[i % Analistas.Length];

            // Espalha as aberturas nas últimas ~6 semanas (do mais antigo até hoje),
            // sempre no passado: pelo menos 1 hora antes de "agora".
            var diasAtras = DiasDeHistorico - (i * (DiasDeHistorico + 1) / total);
            var abertura = agora.AddDays(-diasAtras).AddHours(-(1 + i % 9));

            // O chamado passa pelas regras do domínio (título, solicitante, analista, solução).
            var chamado = new Chamado(tema.Titulo, tema.Descricao, tema.Prioridade, solicitante, tema.ProjetoId);
            DateTime? encerramento = null;

            var recente = diasAtras <= DiasConsideradosRecentes;
            // Recentes: um terço aberto, um terço em andamento, um terço encerrado.
            // Antigos: quase todos encerrados (veja CicloDosAntigos).
            var situacao = recente ? (Situacao)(i % 3) : (i % CicloDosAntigos) switch
            {
                PosicaoDoAntigoAberto => Situacao.Aberto,
                PosicaoDoAntigoEmAndamento => Situacao.EmAndamento,
                _ => Situacao.Encerrado
            };

            if (situacao == Situacao.EmAndamento)
            {
                chamado.IniciarAtendimento(analistaId);
            }
            else if (situacao == Situacao.Encerrado)
            {
                chamado.Encerrar(tema.Solucao, analistaId);
                var prazoEmHoras = Sla.DiasDePrazo(tema.Prioridade) * 24.0;
                var calculado = abertura.AddHours(prazoEmHoras * FracoesDoPrazo[i % FracoesDoPrazo.Length]);
                // Nunca depois de "agora": um encerramento no futuro não faz sentido.
                encerramento = calculado < agora ? calculado : agora.AddMinutes(-(10 + i));
            }

            banco.Chamados.Add(chamado);

            // As datas do domínio são DateTime.Now (o momento real de abrir/encerrar).
            // Para simular o passado, trocamos só o valor que vai ser gravado, pelo EF:
            // Entry(...).Property(...).CurrentValue mexe no valor que o EF vai salvar,
            // sem criar no domínio um jeito de mudar a data (o que abriria brecha para fraudar o SLA).
            banco.Entry(chamado).Property(c => c.DataAbertura).CurrentValue = abertura;
            if (encerramento is not null)
            {
                banco.Entry(chamado).Property(c => c.DataEncerramento).CurrentValue = encerramento;
            }
        }

        // Um SaveChanges só = uma transação: ou entram todos, ou nenhum.
        banco.SaveChanges();
        return total;
    }
}
