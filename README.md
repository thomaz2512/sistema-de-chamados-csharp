# Sistema de Chamados em C#

Sistema simples de chamados de TI, com API, banco e telas: abrir, listar, editar, iniciar atendimento e encerrar chamados; cadastro de analistas e projetos; prazo de atendimento (SLA) por prioridade; e um painel com os números da semana para levar a uma reunião.

> **Projeto de estudo.** O objetivo é estudar e saber explicar cada parte (veja [`docs/GUIA-DE-ESTUDO.md`](docs/GUIA-DE-ESTUDO.md)). Usa **só dados fictícios**.

> **Roda só localmente.** Não tem login nem controle de acesso: **não exponha na rede** nem publique em servidor.

## Sobre

Projeto pessoal de estudo de C# e .NET. Não é experiência profissional nem um sistema usado de verdade.

## O que o sistema faz

- **Chamados:** título, descrição, prioridade (Baixa, Média, Alta), situação (Aberto, Em andamento, Encerrado), solicitante e, opcionalmente, um projeto. Todo chamado nasce Aberto; chamado encerrado não pode ser editado nem encerrado de novo.
- **Iniciar atendimento** e **encerrar** exigem escolher o **analista**. Encerrar exige também a **solução** (o que foi feito, de 10 a 2000 caracteres) e grava a data de encerramento.
- **Analistas e projetos:** cadastro e lista. Um projeto pode ser **concluído** (some da lista de projetos ao criar chamado) e **reativado**. Ainda não dá para editar nem excluir analistas e projetos.
- **SLA por prioridade**, em dias corridos a partir da abertura: Alta 1 dia, Média 3, Baixa 5. Cada chamado mostra a situação do prazo: *Dentro do prazo*, *Vence em breve* (faltam menos de 24 h), *Atrasado*, *Cumprido no prazo* ou *Cumprido com atraso*.
- **Painel** (`/Painel`) para reunião: cartões com os totais, SLA por prioridade, desempenho dos analistas, projetos com chamados abertos, lista "Para discutir na reunião" (atrasados e que vencem em breve) e chamados abertos por setor. Período de 7, 30 ou 90 dias, e CSS próprio para impressão.
- **Banco:** 5 analistas e 4 projetos fictícios entram junto com a migration. Há também **48 chamados de exemplo** opcionais (veja abaixo).
- **SQL puro de estudo** em `sql/consultas.sql` (11 consultas, de SELECT simples a JOIN com GROUP BY e HAVING).

## Tecnologias

.NET 10 (C#), ASP.NET Core (MVC e API com controllers), Entity Framework Core, SQLite e xUnit.

## Requisitos

- [.NET 10 SDK](https://dotnet.microsoft.com/download) (`dotnet --version` deve mostrar 10.x).
- `dotnet-ef`, como ferramenta local (fixada em `dotnet-tools.json`): `dotnet tool restore`. Só é preciso para criar ou aplicar migrations à mão.

## Como rodar

```bash
dotnet build
dotnet test                                # 183 testes passando em 17/12/2026 (o número muda quando entram testes novos)
dotnet run --project src/Chamados.Web      # o endereço aparece no terminal
```

- Ao iniciar, o app aplica a migration sozinho (`Database.Migrate()` no `Program.cs`) e cria o banco com os dados fictícios iniciais (seed). Opcional, à mão: `dotnet ef database update --project src/Chamados.Web`.
- O banco é o arquivo `src/Chamados.Web/chamados.db` (connection string em `src/Chamados.Web/appsettings.json`). Ele não vai para o Git (`.gitignore`).
- **Voltar ao seed:** pare o app, apague `src/Chamados.Web/chamados.db` (e os `chamados.db-shm`/`chamados.db-wal`, se existirem) e rode de novo.
- Os testes usam um SQLite temporário e não mexem no `chamados.db`.

### Carregar os chamados de exemplo (para o painel)

```bash
dotnet run --project src/Chamados.Web -- --carregar-exemplos
```

- Cria 48 chamados fictícios (com solicitantes fictícios), espalhados pelas últimas semanas, com datas relativas ao dia em que o comando roda. O app continua rodando normalmente depois da carga.
- Pode rodar de novo sem duplicar: se os exemplos já estiverem no banco, nada é inserido.
- Sem o argumento `--carregar-exemplos`, nada disso acontece. Para tirar os exemplos, volte ao seed (acima).

## Telas (MVC)

| Endereço | O que faz |
|---|---|
| `/` ou `/Chamados` (`?situacao=Aberto`, `EmAndamento` ou `Encerrado`; `?projetoId=2`) | lista de chamados, com filtro, tempo em aberto e situação do SLA |
| `/Chamados/Detalhes/{id}` | detalhes (prazo, SLA, analista, projeto, solução), com botões Editar, Iniciar atendimento e Encerrar |
| `/Chamados/Criar` | novo chamado (projeto opcional; só aparecem projetos ativos) |
| `/Chamados/Editar/{id}` | editar (não deixa se estiver encerrado) |
| `/Chamados/IniciarAtendimento/{id}` | página para escolher o analista e passar o chamado de Aberto para Em andamento |
| `/Chamados/Encerrar/{id}` | encerramento: escolher o analista e preencher **"O que foi feito para resolver?"** (de 10 a 2000 caracteres) |
| `/Analistas` e `/Analistas/Criar` | lista e cadastro de analistas |
| `/Projetos` e `/Projetos/Criar` | lista e cadastro de projetos; botões para concluir e reativar (POST `/Projetos/DefinirAtivo/{id}`) |
| `/Painel` (`?dias=7`, `30` ou `90`; o padrão é 7) | painel para reunião, com versão para impressão |

## API (JSON)

| Verbo | Rota | Respostas |
|---|---|---|
| GET | `/api/chamados` | 200 |
| GET | `/api/chamados/{id}` | 200, 404 |
| GET | `/api/chamados/por-situacao/{situacao}` | 200, 400 |
| POST | `/api/chamados` (`projetoId` opcional) | 201, 400 |
| PUT | `/api/chamados/{id}` | 200, 400, 404, 409 |
| POST | `/api/chamados/{id}/iniciar-atendimento` (corpo `{"analistaId": 1}`) | 200, 400, 404, 409 |
| POST | `/api/chamados/{id}/encerrar` (corpo `{"solucao": "...", "analistaId": 1}`) | 200, 400, 404, 409 |
| DELETE | `/api/chamados/{id}` | 204, 404 |
| GET | `/api/solicitantes` | 200 |
| GET | `/api/solicitantes/{id}` | 200, 404 |
| POST | `/api/solicitantes` | 201, 400 |
| PUT | `/api/solicitantes/{id}` | 200, 400, 404 |
| DELETE | `/api/solicitantes/{id}` | 204, 404, 409 (tem chamados) |
| GET | `/api/analistas` | 200 |
| GET | `/api/analistas/{id}` | 200, 404 |
| POST | `/api/analistas` (`equipe` opcional) | 201, 400 |
| GET | `/api/projetos` | 200 |
| GET | `/api/projetos/{id}` | 200, 404 |
| POST | `/api/projetos` (nasce ativo) | 201, 400 |

- **Iniciar atendimento:** sem analista ou com analista que não existe, 400; chamado já em andamento ou encerrado, 409.
- **Encerrar:** a solução precisa ter de 10 a 2000 caracteres (sem contar os espaços das pontas) e o analista precisa existir; senão, 400. Chamado já encerrado: 409.
- A resposta dos chamados traz, entre outros, `solucao`, `analistaId`, `nomeDoAnalista`, `projetoId`, `nomeDoProjeto`, `prazoSla` e `situacaoSla`.
- Chamados encerrados **antes da versão com solução** não têm solução gravada (a coluna fica `NULL`); a tela de Detalhes mostra "Encerrado sem registro de solução (antes desta versão).". Chamados antigos também podem ficar sem analista e sem projeto.

Erros vêm no formato ProblemDetails. Pedidos prontos para testar: `src/Chamados.Web/Chamados.http`.

## Estrutura

```
src/Chamados.Dominio/   classes e regras (Chamado, Solicitante, Analista, Projeto, Sla, enums, exceção, limites)
src/Chamados.Web/       ASP.NET Core: Controllers (telas e Api/), Views, ViewModels, Dados (EF Core, seed
                        e DadosDeExemplo), Migrations, wwwroot (CSS, inclusive o de impressão do painel)
tests/Chamados.Testes/  testes xUnit (unidade e integração)
sql/consultas.sql       SQL puro de estudo: SELECT, WHERE, GROUP BY, INNER JOIN, LEFT JOIN, COALESCE,
                        HAVING e as contas do painel (por analista, por projeto, por setor)
docs/chamados/          3 chamados fictícios de manutenção (erro, melhoria e dúvida)
docs/GUIA-DE-ESTUDO.md  explicação do código, etapa por etapa, com perguntas de entrevista
```

## E com SQL Server?

Trocar o pacote `Microsoft.EntityFrameworkCore.Sqlite` por `Microsoft.EntityFrameworkCore.SqlServer`, `UseSqlite` por `UseSqlServer` no `Program.cs`, e a connection string (algo como `Server=...;Database=Chamados;Trusted_Connection=True;`). Precisa de um servidor SQL Server rodando, e as migrations teriam de ser geradas de novo, porque os tipos das colunas mudam (`TEXT` → `nvarchar`, `datetime2`...). Senhas da connection string nunca vão para o Git. **Não testado** neste projeto.

## .NET Framework x .NET atual (só teoria)

O .NET Framework só roda no Windows, então aqui ele não foi usado.

| .NET Framework (até 4.8) | .NET atual (5 em diante; aqui, .NET 10) |
|---|---|
| Só Windows (IIS) | Multiplataforma (Windows, Linux, macOS) |
| ASP.NET MVC 5 / Web API 2, sobre `System.Web` | ASP.NET Core (MVC e API no mesmo framework) |
| Configuração em `Web.config` (XML), `Global.asax` | `Program.cs` + `appsettings.json` |
| Injeção de dependência por biblioteca de terceiros | Injeção de dependência nativa |
| Entity Framework 6 | Entity Framework Core |
| Pacotes em `packages.config` | `PackageReference` no `.csproj` |
| Só recebe correções; sem versões novas | Mais rápido, versões anuais, com versões LTS (suporte longo), como o .NET 10 |

## Limitações conhecidas

- As telas e a **impressão do painel não foram testadas num navegador real**, só com `curl` e testes de integração (a validação no navegador, a aparência e o resultado impresso não foram vistos).
- Datas são gravadas **sem fuso** no SQLite (o código usa `DateTime.Now`); o formato da data no JSON pode mudar depois que o chamado é lido de novo do banco.
- Um chamado de prioridade **Alta já nasce "Vence em breve"**: o prazo inteiro é de 24 h, igual ao limite do aviso. É uma decisão, não um erro.
- O SLA conta **dias corridos** (inclui fins de semana e feriados).
- **Analistas e projetos não podem ser editados nem excluídos** (só criados; projetos podem ser concluídos e reativados).
- Um teste de tela (`Index_ChamadoAberto_MostraHaQuantosDiasEstaAberto`) calcula o resultado esperado com a data do dia em que roda; se o relógio da máquina estiver antes da data do seed (01/12/2026), o teste falha.
- Sem login, sem paginação e sem a opção de reabrir chamado.
