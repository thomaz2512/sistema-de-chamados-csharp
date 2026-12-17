using Chamados.Dominio;
using Microsoft.EntityFrameworkCore;

namespace Chamados.Web.Dados;

// Seed: dados fictícios para o banco não começar vazio.
//
// Por que HasData? Os dados entram na própria migration: quem aplica a migration
// (no app, nos testes ou com "dotnet ef database update") recebe os mesmos registros,
// com os mesmos Ids. Em troca, os valores precisam ser fixos (por isso as datas
// abaixo são escritas à mão, e não DateTime.Now).
//
// Usamos objetos anônimos (new { ... }) porque as propriedades do domínio têm
// "private set"; o EF Core preenche as colunas pelo nome.
public static class DadosIniciais
{
    // Ids do seed usados em outros lugares (DadosDeExemplo e testes), para não repetir números soltos.
    public const int AnalistaPaula = 1;
    public const int AnalistaDiego = 2;
    public const int AnalistaSofia = 3;
    public const int AnalistaTiago = 4;
    public const int AnalistaRodrigo = 5;
    public const int ProjetoImpressoras = 1;
    public const int ProjetoEmail = 2;
    public const int ProjetoNotebooks = 3;
    public const int ProjetoVpn = 4;

    public static void Configurar(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Solicitante>().HasData(
            new { Id = 1, Nome = "Ana Souza", Setor = "Financeiro" },
            new { Id = 2, Nome = "Carlos Lima", Setor = "Recursos Humanos" },
            // Marina não tem chamados: aparece no LEFT JOIN e some no INNER JOIN (sql/consultas.sql).
            new { Id = 3, Nome = "Marina Alves", Setor = "Compras" });

        // Analistas e projetos são tabelas novas (migration AdicionaAnalistasProjetosESla),
        // então o HasData não corre o risco de bater com Ids que o João já criou.
        // Rodrigo não tem chamados no seed: serve para o LEFT JOIN de sql/consultas.sql.
        modelBuilder.Entity<Analista>().HasData(
            new { Id = AnalistaPaula, Nome = "Paula Mendes", Equipe = "Suporte N1" },
            new { Id = AnalistaDiego, Nome = "Diego Martins", Equipe = "Suporte N1" },
            new { Id = AnalistaSofia, Nome = "Sofia Rezende", Equipe = "Suporte N2" },
            new { Id = AnalistaTiago, Nome = "Tiago Barbosa", Equipe = "Infraestrutura" },
            new { Id = AnalistaRodrigo, Nome = "Rodrigo Campos", Equipe = "Infraestrutura" });

        modelBuilder.Entity<Projeto>().HasData(
            new { Id = ProjetoImpressoras, Nome = "Troca de impressoras", Descricao = "Substituir as impressoras antigas dos andares.", Ativo = true },
            new { Id = ProjetoEmail, Nome = "Migração de e-mail", Descricao = "Levar as caixas de e-mail para o servidor novo.", Ativo = true },
            new { Id = ProjetoNotebooks, Nome = "Novos notebooks do Financeiro", Descricao = "Entregar e configurar os notebooks novos.", Ativo = true },
            new { Id = ProjetoVpn, Nome = "Acesso remoto (VPN)", Descricao = "Liberar VPN para quem trabalha de casa.", Ativo = true });

        modelBuilder.Entity<Chamado>().HasData(
            new
            {
                Id = 1,
                Titulo = "Impressora não imprime",
                Descricao = "Impressora do 2º andar mostra erro de papel.",
                Prioridade = Prioridade.Media,
                Situacao = Situacao.Aberto,
                DataAbertura = new DateTime(2026, 12, 1, 9, 0, 0),
                SolicitanteId = 1
            },
            new
            {
                Id = 2,
                Titulo = "Sem acesso ao e-mail",
                Descricao = "Senha expirou e não consigo trocar.",
                Prioridade = Prioridade.Alta,
                Situacao = Situacao.EmAndamento,
                DataAbertura = new DateTime(2026, 12, 2, 10, 30, 0),
                SolicitanteId = 2
            },
            new
            {
                Id = 3,
                Titulo = "Instalar leitor de PDF",
                Prioridade = Prioridade.Baixa,
                Situacao = Situacao.Encerrado,
                DataAbertura = new DateTime(2026, 12, 3, 14, 0, 0),
                DataEncerramento = new DateTime(2026, 12, 3, 15, 15, 0),
                Solucao = "Instalei o leitor de PDF gratuito pela central de software e testei abrindo um arquivo de exemplo.",
                SolicitanteId = 1
            });
    }
}
