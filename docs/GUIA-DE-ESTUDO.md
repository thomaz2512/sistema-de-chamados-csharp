# Guia de estudo: Sistema de Chamados em C#

## Antes de começar: leia isto

Este guia acompanha o código do projeto. A meta é conseguir explicar cada parte **com as suas palavras**.

Este guia serve para isso: para cada etapa, ele explica os conceitos usando **os arquivos reais do projeto**, com trechos curtos de código, e termina com 3 perguntas de entrevista com respostas modelo. Leia com o código aberto ao lado. Quando o guia fala no **enunciado**, são os requisitos combinados no começo do projeto (os campos e as regras do chamado vistos na Etapa 1); o que veio depois está marcado como decisão de implementação ou como melhoria. Uma boa forma de estudar é tentar responder às perguntas em voz alta antes de ler a resposta.

## Sumário

- [Etapa 0: Ambiente (.NET, solução e projetos)](#etapa-0-ambiente-net-solução-e-projetos)
- [Etapa 1: C# básico e as regras do chamado](#etapa-1-c-básico-e-as-regras-do-chamado)
- [Etapa 2: Primeira API](#etapa-2-primeira-api)
- [Etapa 3: Banco de dados](#etapa-3-banco-de-dados)
- [Etapa 4: Telas com MVC](#etapa-4-telas-com-mvc)
- [Etapa 5: Manutenção](#etapa-5-manutenção)
- [Etapa 6: Fechamento](#etapa-6-fechamento)
- [Melhoria pós-projeto: solução ao encerrar](#melhoria-pós-projeto-solução-ao-encerrar)
- [Melhoria pós-projeto: analistas, projetos, SLA e painel](#melhoria-pós-projeto-analistas-projetos-sla-e-painel)

---

## Etapa 0: Ambiente (.NET, solução e projetos)

### O que é o SDK do .NET

O **SDK** (Software Development Kit) é o pacote que você instala para *criar* programas em .NET. Ele traz o compilador de C#, o comando `dotnet` e as bibliotecas padrão. Comparando com o que você já usou: é como ter o PHP + o Composer + o `php artisan` num comando só.

Aqui o SDK foi instalado sem `sudo`, na pasta `~/.dotnet` (versão 10.0.405, .NET 10). Se o terminal disser `dotnet: comando não encontrado`, falta colocar essa pasta no PATH:

```bash
export DOTNET_ROOT="$HOME/.dotnet"
export PATH="$HOME/.dotnet:$HOME/.dotnet/tools:$PATH"
dotnet --version
```

### Solução (.sln) e projetos (.csproj)

- Um **projeto** (`.csproj`) é um conjunto de arquivos `.cs` que vira um programa ou uma biblioteca. O `.csproj` diz qual versão do .NET usar e de quais pacotes e outros projetos ele depende (papel parecido com o `composer.json`).
- A **solução** (`Chamados.sln`) é só uma "pasta de projetos": agrupa vários projetos para compilar e testar tudo de uma vez.

Este repositório tem 3 projetos:

| Projeto | Pasta | O que tem |
|---|---|---|
| `Chamados.Dominio` | `src/Chamados.Dominio` | As classes do negócio (Chamado, Solicitante, enums) e as regras. É uma biblioteca: não roda sozinha. |
| `Chamados.Web` | `src/Chamados.Web` | O site/API (ASP.NET Core). Usa o projeto Dominio. |
| `Chamados.Testes` | `tests/Chamados.Testes` | Os testes automáticos com xUnit. |

As dependências entre eles aparecem nos `.csproj`:

```xml
<!-- src/Chamados.Web/Chamados.Web.csproj -->
<ProjectReference Include="..\Chamados.Dominio\Chamados.Dominio.csproj" />
```

```xml
<!-- tests/Chamados.Testes/Chamados.Testes.csproj -->
<ProjectReference Include="..\..\src\Chamados.Dominio\Chamados.Dominio.csproj" />
<ProjectReference Include="..\..\src\Chamados.Web\Chamados.Web.csproj" />
```

**Por que separar?** As regras do chamado (título obrigatório, não editar chamado encerrado etc.) ficam no `Dominio`, que não sabe nada de web nem de banco. Assim:

- a mesma regra vale para a API, para as telas e para os testes, sem copiar código;
- dá para testar as regras sem subir o site;
- o projeto de testes fica fora do que vai para "produção".

No Laravel, tudo costuma ficar num projeto só (Models, Controllers, testes na pasta `tests/`). Em .NET é comum dividir em projetos; aqui foram só 3, para não complicar.

### Comandos do dia a dia

Rode na pasta raiz (onde está o `Chamados.sln`):

| Comando | O que faz |
|---|---|
| `dotnet build` | Compila todos os projetos da solução. Mostra erros de compilação (C# confere tipos antes de rodar, diferente do PHP). |
| `dotnet test` | Compila e roda os testes do `Chamados.Testes`. |
| `dotnet run --project src/Chamados.Web` | Sobe o site/API localmente. |

---

## Etapa 1: C# básico e as regras do chamado

Arquivos desta etapa:

- `src/Chamados.Dominio/Chamado.cs`: a classe do chamado e as regras.
- `src/Chamados.Dominio/Solicitante.cs`: a classe do solicitante.
- `src/Chamados.Dominio/Prioridade.cs` e `Situacao.cs`: os enums.
- `src/Chamados.Dominio/RegraDeNegocioException.cs`: a exceção própria.
- `src/Chamados.Dominio/Mensagens.cs`: os textos de erro, num lugar só.
- `src/Chamados.Dominio/ConsultasDeChamados.cs`: consultas com LINQ.
- `tests/Chamados.Testes/ChamadoTestes.cs`, `SolicitanteTestes.cs`, `ConsultasDeChamadosTestes.cs`: os testes.

### Classe e objeto

- **Classe** é o molde: descreve quais dados e quais ações algo tem.
- **Objeto** é uma "coisa" criada a partir do molde, com `new`.

Exemplo do dia a dia num sistema de chamados como o GLPI: "chamado" é o conceito (a classe); o chamado nº 1234 "Impressora não imprime" é um objeto.

```csharp
// src/Chamados.Dominio/Solicitante.cs
public class Solicitante
{
    ...
}
```

```csharp
// tests/Chamados.Testes/SolicitanteTestes.cs
var solicitante = new Solicitante(" Bruno Teste ", "Compras");
```

`var` deixa o compilador descobrir o tipo sozinho (aqui, `Solicitante`). O tipo continua fixo; só não precisa escrever.

### Propriedade (e o `private set`)

**Propriedade** é um dado do objeto, com regras de leitura (`get`) e de escrita (`set`).

```csharp
// src/Chamados.Dominio/Chamado.cs
public int Id { get; private set; }
public string Titulo { get; private set; } = string.Empty;
public string? Descricao { get; private set; }
public DateTime? DataEncerramento { get; private set; }
```

- `get` público: qualquer código pode **ler** `chamado.Titulo`.
- `private set`: só a **própria classe** pode **alterar**. De fora, `chamado.Situacao = Situacao.Aberto;` nem compila.

**Por que `private set`?** Para obrigar quem usa a classe a passar pelos métodos que têm as regras. Se `Situacao` tivesse `set` público, qualquer parte do sistema poderia "reabrir" um chamado encerrado ou encerrar sem gravar a data. Com `private set`, o único jeito de encerrar é chamar `Encerrar(solucao, analistaId)`, que confere as regras e grava a data e a solução. (O Entity Framework, que vai ser usado na etapa 3, consegue preencher essas propriedades mesmo assim, ao ler do banco.)

Outros detalhes que aparecem no arquivo:

- `string?` e `DateTime?`: o `?` quer dizer que o valor **pode ser `null`**. `DataEncerramento` é `null` até o chamado ser encerrado.
- `= string.Empty`: valor inicial, para o título nunca ser `null`.
- **Propriedade calculada**, que não guarda nada, só calcula a partir de outra:

```csharp
public bool EstaEncerrado => Situacao == Situacao.Encerrado;
```

Comparando com Laravel: num Model Eloquent, os campos ficam em `$attributes` e qualquer um faz `$chamado->situacao = 'x'`. Em C#, cada campo é declarado com tipo, e dá para controlar quem altera.

### Construtor (e o construtor privado para o EF Core)

O **construtor** é o método que roda quando você faz `new`. Ele tem o mesmo nome da classe e serve para criar o objeto já em estado válido (parecido com o `__construct` do PHP).

```csharp
// src/Chamados.Dominio/Chamado.cs
public Chamado(string titulo, string? descricao, Prioridade prioridade, int solicitanteId)
{
    if (solicitanteId <= 0)
    {
        throw new RegraDeNegocioException(Mensagens.SolicitanteObrigatorio);
    }

    DefinirDados(titulo, descricao, prioridade);
    SolicitanteId = solicitanteId;
    Situacao = Situacao.Aberto;
    DataAbertura = DateTime.Now;
}
```

É aqui que ficam três regras do enunciado:

- **solicitante obrigatório** (o `if` do início);
- **título obrigatório** (dentro de `DefinirDados`, que também é usado por `Editar`, para a regra ficar num lugar só);
- **todo chamado começa como Aberto** (`Situacao = Situacao.Aberto`), com a data de abertura gravada.

A classe `Chamado` tem **dois construtores públicos** (isso se chama *sobrecarga*: mesmo nome, parâmetros diferentes). Um recebe o `int solicitanteId` (caso da API, quando o solicitante já existe) e o outro recebe o objeto `Solicitante` (usado nos testes e, segundo o comentário do código, no seed do banco).

E tem um **construtor privado, vazio**:

```csharp
// Construtor privado para o Entity Framework carregar o chamado do banco.
private Chamado()
{
}
```

Por quê? Quando o Entity Framework Core (etapa 3) lê uma linha do banco, ele precisa criar o objeto **antes** de preencher as propriedades. Ele usa esse construtor vazio. Como é `private`, o nosso código não consegue usá-lo para criar um chamado sem título, então as regras continuam protegidas. `Solicitante` tem o mesmo padrão.

### Enum

**Enum** é um tipo com uma lista fechada de valores.

```csharp
// src/Chamados.Dominio/Prioridade.cs
public enum Prioridade
{
    Baixa,
    Media,
    Alta
}
```

```csharp
// src/Chamados.Dominio/Situacao.cs
public enum Situacao
{
    Aberto,
    EmAndamento,
    Encerrado
}
```

Sem enum, a prioridade seria um texto solto (`"alta"`, `"Alta"`, `"ALTA"`...) ou um número mágico. Com enum, escrever `Prioridade.Urgente` dá erro de compilação. Por baixo, cada valor é um número: `Baixa = 0`, `Media = 1`, `Alta = 2`. Repare que no código é `Media`, sem acento.

### Exceção própria: `RegraDeNegocioException`

**Exceção** é um objeto que representa um erro. Quando é lançada com `throw`, interrompe o código até alguém tratá-la com `try/catch` (igual ao PHP).

```csharp
// src/Chamados.Dominio/RegraDeNegocioException.cs
public class RegraDeNegocioException : Exception
{
    public RegraDeNegocioException(string mensagem) : base(mensagem)
    {
    }
}
```

- `: Exception` quer dizer **herança**: `RegraDeNegocioException` "é uma" `Exception` e ganha tudo dela (por exemplo, a propriedade `Message`).
- `: base(mensagem)` passa a mensagem para o construtor da classe-mãe, que guarda o texto em `Message`.

**Por que uma exceção própria?** Para separar "o usuário quebrou uma regra" (ex.: editar chamado encerrado) de "deu um erro inesperado" (ex.: banco fora do ar). O comentário no arquivo diz que a API vai transformar essa exceção numa resposta 409 ou 400; isso é assunto da etapa 2.

Os textos das mensagens ficam em `src/Chamados.Dominio/Mensagens.cs`, como constantes (`const`):

```csharp
public const string ChamadoJaEncerrado = "Este chamado já está encerrado.";
```

Assim, o código e os testes usam o mesmo nome (`Mensagens.ChamadoJaEncerrado`) e o texto fica num lugar só.

### Os métodos com as regras: `Editar`, `IniciarAtendimento`, `Encerrar`

```csharp
// src/Chamados.Dominio/Chamado.cs
public void Encerrar(string solucao, int analistaId)
{
    if (EstaEncerrado)
    {
        throw new RegraDeNegocioException(Mensagens.ChamadoJaEncerrado);
    }

    ValidarAnalista(analistaId); // analistaId <= 0 lança AnalistaObrigatorio

    // "?.Trim()": tira espaços do começo e do fim; se vier null, continua null.
    var solucaoLimpa = solucao?.Trim();
    if (string.IsNullOrEmpty(solucaoLimpa))
    {
        throw new RegraDeNegocioException(Mensagens.SolucaoObrigatoria);
    }

    if (solucaoLimpa.Length < Limites.TamanhoMinimoDaSolucao)
    {
        throw new RegraDeNegocioException(Mensagens.SolucaoMuitoCurta);
    }

    if (solucaoLimpa.Length > Limites.TamanhoMaximoDaSolucao)
    {
        throw new RegraDeNegocioException(Mensagens.SolucaoMuitoLonga);
    }

    Situacao = Situacao.Encerrado;
    DataEncerramento = DateTime.Now;
    Solucao = solucaoLimpa;
    AnalistaId = analistaId;
}
```

- **Ao encerrar, grava a data de encerramento** e a **solução** (o que foi feito). A solução foi acrescentada depois do projeto pronto; veja [Melhoria pós-projeto: solução ao encerrar](#melhoria-pós-projeto-solução-ao-encerrar).
- **Não dá para encerrar de novo**: lança a exceção, e a primeira data e a primeira solução continuam valendo.
- **O analista é obrigatório** (quem encerrou passa a ser o responsável) e **a solução também**: vazia, com menos de 10 ou com mais de 2000 caracteres (depois do `Trim`), lança a exceção.
- `Editar(...)` faz a mesma checagem e lança `ChamadoEncerradoNaoPodeSerEditado`: **chamado encerrado não pode ser editado**.
- `IniciarAtendimento(analistaId)` muda de `Aberto` para `EmAndamento` e grava o analista. Lança exceção se o chamado já estiver encerrado, já estiver em andamento ou se o analista não for informado.
- O analista entrou depois do projeto pronto; veja [Melhoria pós-projeto: analistas, projetos, SLA e painel](#melhoria-pós-projeto-analistas-projetos-sla-e-painel).

Repare no estilo: primeiro os `if` que barram o caso errado (com `throw`), depois o caminho normal. Isso se chama *guard clause* e evita `if` dentro de `if`.

### Decisões de implementação (não vieram do enunciado)

Dois itens foram decididos durante a implementação. Saiba disso para não dizer em entrevista que "era requisito":

1. **"Solicitante exige nome"**: o construtor de `Solicitante` lança `NomeDoSolicitanteObrigatorio` se o nome vier vazio. O enunciado só diz que o *solicitante* é obrigatório no chamado, não que o *nome* dele é obrigatório. O setor não é validado: se vier `null`, vira texto vazio (`setor?.Trim() ?? string.Empty`).
2. **O método `IniciarAtendimento`** (hoje `IniciarAtendimento(analistaId)`): o enunciado lista a situação `EmAndamento`, mas não diz como um chamado chega nela. Esse método foi criado para isso.

### LINQ: consultar listas como se fosse SQL

**LINQ** é um jeito de filtrar, agrupar e contar listas em C#, com uma ideia parecida com SQL. Está em `src/Chamados.Dominio/ConsultasDeChamados.cs`.

```csharp
// Equivale a: SELECT * FROM Chamados WHERE Situacao = @situacao
public static List<Chamado> FiltrarPorSituacao(IEnumerable<Chamado> chamados, Situacao situacao)
{
    return chamados
        .Where(c => c.Situacao == situacao)
        .ToList();
}
```

- `Where` filtra, como o `WHERE`.
- `c => c.Situacao == situacao` é uma **lambda**: uma função curta e sem nome. Leia como "para cada chamado `c`, ele entra se a situação dele for igual à pedida". No PHP seria algo como `fn($c) => $c->situacao === $situacao`, e lembra o `->filter()` das Collections do Laravel.
- `.ToList()` executa a consulta e devolve uma lista.

```csharp
// Equivale a: SELECT Prioridade, COUNT(*) FROM Chamados GROUP BY Prioridade
public static Dictionary<Prioridade, int> ContarPorPrioridade(IEnumerable<Chamado> chamados)
{
    return chamados
        .GroupBy(c => c.Prioridade)
        .ToDictionary(grupo => grupo.Key, grupo => grupo.Count());
}
```

- `GroupBy` agrupa pela prioridade, como o `GROUP BY`.
- Cada grupo tem uma `Key` (a prioridade) e os chamados dele; `Count()` conta.
- O resultado é um **dicionário** (`Dictionary`): prioridade → quantidade. Prioridade sem nenhum chamado não aparece, igual ao `GROUP BY` do SQL.

Outros termos do arquivo:

- `static class` / `static` método: usa direto pelo nome da classe, sem criar objeto: `ConsultasDeChamados.FiltrarPorSituacao(lista, Situacao.Aberto)`.
- `IEnumerable<Chamado>`: "qualquer coisa que dá para percorrer com chamados dentro" (uma lista, um array...). `List<Chamado>` é uma lista de verdade. O `<Chamado>` diz o tipo dos itens (isso se chama *genérico*).

Atenção: aqui o LINQ roda **em memória**, sobre uma lista que já existe. Na etapa 3, o Entity Framework usa a mesma sintaxe de LINQ, mas a transforma em SQL de verdade para o banco.

### Testes com xUnit

Os testes ficam em `tests/Chamados.Testes`. Cada teste é um método que cria objetos, executa uma ação e confere o resultado. Se a conferência falhar, o teste fica vermelho no `dotnet test`.

**`[Fact]`**: um teste com um único cenário.

```csharp
// tests/Chamados.Testes/ChamadoTestes.cs
[Fact]
public void Encerrar_ChamadoJaEncerrado_LancaRegraDeNegocio()
{
    // Arrange (preparar)
    var chamado = CriarChamadoValido();
    chamado.Encerrar(SolucaoValida, AnalistaIdValido);
    var primeiraData = chamado.DataEncerramento;

    // Act (agir) + Assert (conferir que lançou a exceção)
    var erro = Assert.Throws<RegraDeNegocioException>(() => chamado.Encerrar("Outra solução bem diferente", AnalistaIdValido));

    // Assert (conferir)
    Assert.Equal(Mensagens.ChamadoJaEncerrado, erro.Message);
    Assert.Equal(primeiraData, chamado.DataEncerramento);
    // A primeira solução continua valendo.
    Assert.Equal(SolucaoValida, chamado.Solucao);
}
```

(`SolucaoValida` é uma constante no topo da classe de teste: `"Troquei o cabo de rede da impressora."`. No arquivo real não há os comentários Arrange/Act/Assert dentro do método; eles foram colocados aqui para mostrar as três partes. O comentário no topo da classe cita o padrão.)

- **Arrange / Act / Assert**: preparar os dados, executar a ação que está sendo testada e conferir o resultado. Separar assim deixa claro o que o teste verifica.
- `Assert.Throws<T>(() => ...)`: confere que o código lançou aquela exceção e a devolve, para conferir a mensagem.
- O nome do teste segue o padrão `Metodo_Cenario_ResultadoEsperado`. Só de ler o nome, dá para saber o que falhou.
- O teste também confere que a primeira data de encerramento **não mudou**: a tentativa errada não pode estragar o objeto.

**`[Theory]` + `[InlineData]`**: o mesmo teste rodando com vários valores.

```csharp
[Theory]
[InlineData("")]
[InlineData("   ")]
[InlineData(null)]
public void Criar_SemTitulo_LancaRegraDeNegocio(string? titulo)
{
    var erro = Assert.Throws<RegraDeNegocioException>(
        () => new Chamado(titulo!, null, Prioridade.Baixa, SolicitanteIdValido));

    Assert.Equal(Mensagens.TituloObrigatorio, erro.Message);
}
```

Roda 3 vezes, uma para cada `InlineData`. O `!` em `titulo!` diz ao compilador "sei que pode ser `null`, deixa passar": aqui é de propósito, para testar o caso `null`.

Os três arquivos de teste:

- `ChamadoTestes.cs`: criação (com Id e com objeto Solicitante), título vazio, solicitante inválido ou nulo, editar, encerrar (aberto, em andamento, já encerrado), editar encerrado e `IniciarAtendimento`.
- `SolicitanteTestes.cs`: criar com nome e setor (e o `Trim()` dos espaços) e nome vazio.
- `ConsultasDeChamadosTestes.cs`: monta uma lista fictícia (2 abertos, 1 em andamento, 1 encerrado) e testa `FiltrarPorSituacao` (inclusive com lista vazia) e `ContarPorPrioridade`.

Comparando com Laravel: é a mesma ideia do PHPUnit (`public function test_...` e `$this->assertEquals`). Em vez de herdar de `TestCase`, o xUnit usa os atributos `[Fact]` e `[Theory]`.

### Tema para estudar: `DateTime.Now` x UTC e como testar datas

O código usa `DateTime.Now` para gravar `DataAbertura` e `DataEncerramento`. Duas coisas para estudar:

1. **`DateTime.Now` x `DateTime.UtcNow`**: `Now` é o horário local do computador; `UtcNow` é o horário universal (UTC), sem fuso. Em sistemas que rodam em servidores ou com usuários em fusos diferentes, é comum gravar em UTC e converter para o horário local só na tela. Neste projeto, que roda só no seu computador, `Now` funciona, mas é uma boa pergunta de entrevista.
2. **Testar datas**: como `DateTime.Now` muda a cada instante, o teste não consegue comparar com um valor exato. A solução usada em `ChamadoTestes.cs` foi conferir um **intervalo**:

```csharp
var antes = DateTime.Now;
var chamado = CriarChamadoValido();
Assert.InRange(chamado.DataAbertura, antes, DateTime.Now);
```

Uma alternativa mais robusta (não usada aqui) é a classe receber "o relógio" de fora, para o teste poder passar uma data fixa. No .NET atual existe a classe `TimeProvider` para isso. Vale pesquisar; não precisa mudar o projeto.

### Perguntas de entrevista (etapa 1)

**1. Qual a diferença entre classe e objeto? Dê um exemplo do projeto.**

> Classe é o molde, que define dados e comportamentos; objeto é uma instância criada a partir dela, com `new`. No projeto, `Chamado` é a classe, e `new Chamado("Impressora não imprime", "Sala 2", Prioridade.Media, 1)` cria um objeto, um chamado específico com seus próprios valores.

**2. Por que as propriedades do `Chamado` têm `private set`?**

> Para que só a própria classe altere os dados. Assim, quem usa o chamado é obrigado a passar pelos métodos `Editar`, `IniciarAtendimento` e `Encerrar`, que conferem as regras: por exemplo, não dá para mudar a situação para Encerrado sem gravar a data de encerramento, nem editar um chamado já encerrado. As regras ficam num lugar só e valem para a API, as telas e os testes.

**3. O que é um enum e por que usá-lo para a prioridade, em vez de uma string?**

> Enum é um tipo com uma lista fechada de valores; por baixo, cada um é um número. Com `Prioridade` como enum, só existem `Baixa`, `Media` e `Alta`; um valor inválido ou um erro de digitação dá erro de compilação, em vez de virar um texto como "ALTA" ou "urgente" gravado no banco.

---

## Etapa 2: Primeira API

Arquivos desta etapa:

- `src/Chamados.Web/Program.cs`: configuração do app (registro de serviços e JSON).
- `src/Chamados.Web/Controllers/Api/ChamadosApiController.cs`: rotas `api/chamados`.
- `src/Chamados.Web/Controllers/Api/SolicitantesApiController.cs`: rotas `api/solicitantes`.
- `src/Chamados.Web/Controllers/Api/ModelosDaApi.cs`: os DTOs (entrada e saída de JSON). Os limites de tamanho ficavam aqui (`LimitesDaApi`) e depois foram movidos para `src/Chamados.Dominio/Limites.cs` (classe `Limites`).
- `src/Chamados.Web/LeitorDeEnum.cs` (criado depois, na etapa 4): a regra única para ler prioridade e situação a partir de texto.
- `src/Chamados.Web/Controllers/Api/MensagensDaApi.cs`: mensagens de erro que só existem na API.
- `src/Chamados.Web/Chamados.http`: pedidos prontos para testar na mão.
- `tests/Chamados.Testes/ApiChamadosTestes.cs` e `ApiSolicitantesTestes.cs`: testes de integração.

> **Onde ficavam os dados nesta etapa:** numa classe chamada `ChamadosEmMemoria`, registrada como **singleton** (veja "Injeção de dependência" abaixo). Os dados ficavam em listas na memória e **sumiam ao parar o app**: ao subir de novo, voltavam os dados fictícios iniciais. **Na etapa 3, essa classe foi apagada e trocada pelo banco (`AppDbContext`, EF Core + SQLite); veja a [Etapa 3](#etapa-3-banco-de-dados).** Os trechos desta seção marcados "(etapa 2)" mostram a versão antiga, com `_armazenamento`; no código atual, os controllers usam `_banco` e métodos `async`. As rotas, os códigos de status e o JSON continuaram iguais.

### O que é uma API

Uma **API** (aqui, uma API web) é um programa que recebe pedidos pela rede e devolve **dados**, não telas. Quem chama pode ser outro sistema, um app de celular ou uma tela feita em JavaScript.

Exemplo do dia a dia: quando o GLPI se integra com outro sistema (um inventário, um painel), eles conversam por API: um sistema manda "me dá o chamado 1234" e o outro devolve os dados em JSON.

### HTTP: pedido e resposta

Toda conversa é um **pedido** (request) do cliente e uma **resposta** (response) do servidor.

O **pedido** tem:

- **Verbo** (ou método): o que se quer fazer: `GET`, `POST`, `PUT`, `DELETE`.
- **URL**: em qual recurso, por exemplo `http://localhost:5080/api/chamados/1`.
- **Cabeçalhos** (headers): informações extras, no formato `Nome: valor`. Exemplo: `Content-Type: application/json` avisa que o corpo é JSON.
- **Corpo** (body), opcional: os dados enviados, como o JSON de um chamado novo. `GET` e `DELETE` normalmente não têm corpo.

A **resposta** tem:

- **Código de status**: um número que resume o resultado (200, 201, 404...).
- **Cabeçalhos**: por exemplo, `Location` no 201 (veja abaixo).
- **Corpo**, opcional: aqui, sempre JSON (ou vazio, no 204).

Um pedido de verdade, tirado do `Chamados.http`:

```http
POST http://localhost:5080/api/chamados
Content-Type: application/json

{
  "titulo": "Monitor piscando",
  "descricao": "Começou hoje de manhã.",
  "prioridade": "Alta",
  "solicitanteId": 2
}
```

Linha 1: verbo + URL. Linha 2: cabeçalho. Depois da linha em branco: o corpo.

### JSON

**JSON** é um formato de texto para trocar dados: objetos entre `{ }`, com pares `"nome": valor`, e listas entre `[ ]`. É o mesmo que o `json_encode` do PHP produz e que o Laravel devolve quando um controller retorna um array ou um Model.

O ASP.NET Core converte sozinho:

- o JSON do corpo do pedido → um objeto C# (o DTO de entrada);
- o objeto C# que a action devolve → JSON na resposta.

Repare que no C# a propriedade é `Titulo` (maiúscula) e no JSON aparece `titulo` (minúscula). Esse é o padrão do ASP.NET Core (*camelCase*); os testes conferem `corpo.GetProperty("situacao")`, por exemplo.

### Enums como texto: `JsonStringEnumConverter`

Por padrão, um enum sairia no JSON como número (`"prioridade": 2`). Em `Program.cs` foi configurado para sair e entrar como texto:

```csharp
// src/Chamados.Web/Program.cs
builder.Services.AddControllersWithViews()
    .AddJsonOptions(opcoes => opcoes.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
```

Assim, a API devolve `"prioridade": "Alta"` e `"situacao": "Encerrado"`, e aceita `"prioridade": "Alta"` no corpo. É bem mais fácil de ler e de testar.

### Controller, rota e atributos

Um **controller** é a classe que recebe os pedidos. Cada método público dele que atende uma rota se chama **action**.

```csharp
// src/Chamados.Web/Controllers/Api/ChamadosApiController.cs
[ApiController]
[Route("api/chamados")]
public class ChamadosApiController : ControllerBase
{
    [HttpGet]                              // GET api/chamados
    public ActionResult<List<ChamadoResposta>> Listar() { ... }

    [HttpGet("{id:int}")]                  // GET api/chamados/5
    public ActionResult<ChamadoResposta> BuscarPorId(int id) { ... }
    ...
}
```

- Os textos entre `[ ]` em cima da classe ou do método são **atributos**: etiquetas que dão informação extra para o framework (você já viu `[Fact]` nos testes).
- `[Route("api/chamados")]`: o endereço base de todas as actions da classe.
- `[HttpGet]`, `[HttpPost]`, `[HttpPut("{id:int}")]`, `[HttpDelete("{id:int}")]`: qual verbo a action atende e o resto do endereço.
- `{id:int}`: um pedaço variável da URL, que vira o parâmetro `int id`. O `:int` é uma *restrição*: `api/chamados/abc` nem chega na action.
- `: ControllerBase`: a classe-mãe dos controllers de API. Ela dá métodos prontos como `NoContent()`, `CreatedAtAction(...)` e `Problem(...)`.
- O nome é `ChamadosApiController` (e não `ChamadosController`) para não conflitar com o controller das telas da etapa 4, como diz o comentário no arquivo.

Comparando com Laravel: lá as rotas ficam em `routes/api.php` (`Route::get('/chamados/{id}', ...)`). Aqui a rota fica escrita **em cima do próprio método**, com atributos. Isso se chama *roteamento por atributos*.

### As rotas da API

| Verbo | Rota | O que faz | Códigos |
|---|---|---|---|
| GET | `api/chamados` | lista os chamados | 200 |
| GET | `api/chamados/{id}` | busca um chamado | 200, 404 |
| POST | `api/chamados` | cria um chamado | 201, 400 |
| PUT | `api/chamados/{id}` | edita título, descrição e prioridade | 200, 400, 404, 409 |
| POST | `api/chamados/{id}/iniciar-atendimento` | Aberto → EmAndamento | 200, 404, 409 |
| POST | `api/chamados/{id}/encerrar` | encerra e grava a data e a solução (corpo `{"solucao": "..."}`) | 200, 400, 404, 409 |
| DELETE | `api/chamados/{id}` | exclui um chamado | 204, 404 |
| GET | `api/solicitantes` | lista os solicitantes | 200 |
| GET | `api/solicitantes/{id}` | busca um solicitante | 200, 404 |
| POST | `api/solicitantes` | cria um solicitante | 201, 400 |
| PUT | `api/solicitantes/{id}` | edita nome e setor | 200, 400, 404 |
| DELETE | `api/solicitantes/{id}` | exclui um solicitante | 204, 404, 409 |

### GET, POST, PUT, DELETE

- **GET**: só lê. Nunca deve alterar dados.
- **POST**: cria um recurso novo (`POST api/chamados`) ou dispara uma **ação** sobre um recurso.
- **PUT**: substitui os dados de um recurso que já existe (`PUT api/chamados/5`, com o corpo completo).
- **DELETE**: apaga.

Por que **encerrar** é `POST api/chamados/5/encerrar` e não um `PUT` mudando a situação? Porque encerrar não é "trocar um campo": é uma ação com regra (só se não estiver encerrado, e grava a data). O comentário no código diz exatamente isso: "uma ação sobre o chamado, por isso POST e não PUT". Também por isso o DTO de edição (`EdicaoDeChamadoEntrada`) não tem campo de situação: pela API, a situação só muda pelas rotas de ação.

### Códigos de status e onde cada um aparece

| Código | Significado | Onde aparece no código |
|---|---|---|
| **200 OK** | deu certo, com corpo | qualquer action que faz `return ChamadoResposta.De(chamado);` (GET, PUT, encerrar, iniciar-atendimento). Retornar o objeto direto num `ActionResult<T>` vira 200. |
| **201 Created** | criou um recurso | `Criar`, com `CreatedAtAction(...)` |
| **204 No Content** | deu certo, sem corpo | `Excluir`, com `return NoContent();` |
| **400 Bad Request** | o pedido tem dado inválido | validação automática dos DTOs; solicitante inexistente no `Criar`; regra quebrada na criação ou na edição |
| **404 Not Found** | o recurso não existe | quando a busca pelo Id volta `null` (`NaoEncontrado(...)` / `Erro(..., 404)`) |
| **409 Conflict** | pedido válido, mas conflita com o estado atual | editar ou encerrar chamado encerrado, iniciar atendimento de novo, excluir solicitante com chamados |

**400 x 409**: 400 é "o que você mandou está errado" (título vazio). 409 é "o que você mandou estaria certo, mas o recurso está num estado que não permite" (o chamado já está encerrado). No `Editar` do chamado, os dois podem vir da mesma exceção, então o controller confere o estado para decidir:

```csharp
// ChamadosApiController.cs, action Editar (etapa 2, ainda com a memória)
catch (RegraDeNegocioException ex)
{
    // O domínio confere "encerrado" antes do título. Se o chamado está encerrado,
    // é conflito de estado (409); senão, foi dado inválido (400).
    var encerrado = _armazenamento.BuscarChamado(id)?.EstaEncerrado == true;
    var status = encerrado ? StatusCodes.Status409Conflict : StatusCodes.Status400BadRequest;
    return ErroDeRegra(ex.Message, status);
}
```

Na etapa 3 a ideia continuou a mesma, só mais simples: o controller já tem o `chamado` carregado do banco antes do `try`, então faz `var status = chamado.EstaEncerrado ? StatusCodes.Status409Conflict : StatusCodes.Status400BadRequest;`.

Aqui aparece a ligação com a etapa 1: o **domínio** lança `RegraDeNegocioException`, e o **controller** traduz essa exceção num código HTTP. As regras não foram copiadas para a API.

Um detalhe do `Criar`: se o `solicitanteId` não existe, a resposta é **400** (não 404), porque o que não existe é um dado *dentro do corpo*, não o recurso da URL (`api/chamados`).

### 201 Created, `CreatedAtAction` e o cabeçalho `Location`

```csharp
// ChamadosApiController.cs, action Criar
return CreatedAtAction(nameof(BuscarPorId), new { id = chamado.Id }, ChamadoResposta.De(chamado));
```

- Responde **201** com o chamado criado no corpo.
- Monta o cabeçalho **`Location`** com o endereço do recurso novo, usando a rota da action `BuscarPorId` com o `id` informado. Algo como `Location: http://localhost:5080/api/chamados/7`.
- `nameof(BuscarPorId)` escreve o nome do método como texto, mas o compilador confere: se o método mudar de nome, dá erro em vez de quebrar em silêncio.

O teste `Criar_ComDadosValidos_Retorna201AbertoComLocation` confere isso:

```csharp
Assert.EndsWith($"/api/chamados/{id}", resposta.Headers.Location!.ToString());
```

### ProblemDetails: o formato padrão de erro

Todos os erros saem pelo método `Problem(...)`:

```csharp
// ChamadosApiController.cs (etapa 2; na etapa 3 virou um método só, Erro(mensagem, status))
private ObjectResult NaoEncontrado(string mensagem)
{
    return Problem(detail: mensagem, statusCode: StatusCodes.Status404NotFound);
}
```

`Problem` devolve um JSON num formato padrão chamado **ProblemDetails** (RFC 9457, como diz o comentário no código), com campos como `status` e `detail` (onde vai a nossa mensagem). Vantagens: todo erro da API tem o mesmo formato, e não aparece detalhe interno, como o *stack trace*. Os erros da validação automática (próxima seção) também seguem esse padrão, com uma lista `errors` por campo.

### `[ApiController]` e validação com DataAnnotations

O `[ApiController]` em cima da classe liga comportamentos de API. Os dois que este projeto usa:

1. Lê o corpo JSON e preenche o parâmetro da action sozinho (`Criar(NovoChamadoEntrada entrada)`).
2. **Valida o DTO antes de entrar na action.** Se alguma regra falhar, responde **400** sozinho, e o código da action nem roda.

As regras ficam em atributos de **DataAnnotations**, no DTO:

```csharp
// src/Chamados.Web/Controllers/Api/ModelosDaApi.cs (código atual)
public class NovoChamadoEntrada
{
    [Required(ErrorMessage = Mensagens.TituloObrigatorio)]
    [StringLength(Limites.TamanhoMaximoDoTitulo, ErrorMessage = MensagensDaApi.TituloMuitoLongo)]
    public string? Titulo { get; set; }

    [Required(ErrorMessage = MensagensDaApi.PrioridadeObrigatoria)]
    [NomeDoEnum<Prioridade>(ErrorMessage = MensagensDaApi.PrioridadeInvalida)]
    public string? Prioridade { get; set; }

    // Só é chamado depois da validação, quando o texto já é uma prioridade válida.
    public Prioridade PrioridadeEscolhida() => Enum.Parse<Dominio.Prioridade>(Prioridade!, ignoreCase: true);

    [Range(1, int.MaxValue, ErrorMessage = Mensagens.SolicitanteObrigatorio)]
    public int SolicitanteId { get; set; }
    ...
}
```

- `[Required]`: campo obrigatório. Se a prioridade não vier no JSON, dá 400 em vez de virar `Baixa` (o valor 0) sem aviso.
- `[StringLength(100)]`: tamanho máximo. Os números ficam na classe `Limites` (`src/Chamados.Dominio/Limites.cs`), não soltos no código. Ela está no domínio porque três lugares usam os mesmos números: os DTOs da API, os ViewModels das telas e o `AppDbContext` (tamanho das colunas).
- `[Range(1, int.MaxValue)]`: se `solicitanteId` não vier no JSON, ele fica `0` e cai aqui.
- **A prioridade chega como texto** (`string?`), não como o enum. O comentário no arquivo explica: se o tipo fosse `Prioridade`, um valor como `"Urgente"` quebraria a leitura do JSON e o cliente receberia uma mensagem técnica em inglês. Como texto, a validação devolve 400 em português.
- `[NomeDoEnum<Prioridade>]`: um **atributo de validação próprio**, declarado em `src/Chamados.Web/NomeDoEnumAttribute.cs` (herda de `ValidationAttribute`; é usado pelos DTOs da API e pelo ViewModel das telas). Ele usa o `LeitorDeEnum` (abaixo) para conferir se o texto é `Baixa`, `Media` ou `Alta`. Se o campo vier `null`, ele deixa passar, porque quem obriga o campo é o `[Required]`.
- `PrioridadeEscolhida()`: converte o texto já validado no enum, para o controller passar ao domínio.

A regra de leitura fica num lugar só, `src/Chamados.Web/LeitorDeEnum.cs`, usada pela API e pelas telas:

```csharp
// src/Chamados.Web/LeitorDeEnum.cs
public static bool TentarLer<TEnum>(string? texto, out TEnum valor) where TEnum : struct, Enum
{
    valor = default;
    var nome = Enum.GetNames<TEnum>()
        .FirstOrDefault(n => string.Equals(n, texto, StringComparison.OrdinalIgnoreCase));
    if (nome is null)
    {
        return false;
    }

    valor = Enum.Parse<TEnum>(nome);
    return true;
}
```

- Aceita **só o nome** do valor, **sem diferenciar maiúsculas**: `"Alta"`, `"alta"` e `"ALTA"` passam.
- **Recusa números**: `"2"` não é nome de nenhum valor, então dá 400. (O `Enum.TryParse` comum aceitaria `"2"` e gravaria `Alta` sem aviso, como diz o comentário do arquivo.)
- `out TEnum valor`: um parâmetro de **saída**. O método devolve `true`/`false` e, por esse parâmetro, o valor lido. É o padrão "Try..." do C# (como `int.TryParse`).
- `<TEnum> ... where TEnum : struct, Enum`: método **genérico**; serve para qualquer enum (`Prioridade`, `Situacao`).

> **Histórico:** na etapa 2, o DTO tinha `Prioridade? Prioridade` (o próprio enum, com `?`) e usava o atributo padrão `[EnumDataType]`, e os limites ficavam em `LimitesDaApi`, dentro de `ModelosDaApi.cs`. Depois a prioridade virou texto, e na etapa 4 o `[EnumDataType]` foi trocado pelo `[NomeDoEnum<>]`, porque, segundo o comentário no código, ele aceitava `"2"` e diferenciava maiúsculas.

Comparando com Laravel: é o mesmo papel do `$request->validate(['titulo' => 'required|max:100'])`, só que as regras ficam em cima das propriedades da classe.

As mensagens do `[Required]` usam as mesmas constantes do domínio (`Mensagens.TituloObrigatorio`), então o usuário vê o mesmo texto venha o erro da validação ou da regra.

### DTOs: por que não devolver a entidade

**DTO** (Data Transfer Object) é uma classe simples, só com dados, feita para entrar e sair pela API. Aqui:

- **entrada:** `NovoChamadoEntrada`, `EdicaoDeChamadoEntrada`, `SolicitanteEntrada`;
- **saída:** `ChamadoResposta`, `SolicitanteResposta`.

Por que não receber e devolver o `Chamado` direto? O comentário em `ModelosDaApi.cs` dá dois motivos:

1. **Ciclo no JSON:** `Chamado` aponta para `Solicitante`, que tem a lista `Chamados`, que aponta de volta para o `Solicitante`... O conversor de JSON entraria em ciclo.
2. **Controle do que entra e sai:** a API escolhe exatamente o que o cliente pode enviar e ver. Exemplo: `EdicaoDeChamadoEntrada` não tem `SolicitanteId` nem `Situacao`, então não dá para trocar o solicitante nem "reabrir" um chamado por um PUT.

E um terceiro motivo, que vem da etapa 1: o `Chamado` tem `private set` e construtor com regras, então não é feito para ser preenchido "de fora" pelo JSON.

As saídas usam **`record`**, um jeito curto de declarar uma classe só com dados:

```csharp
public record SolicitanteResposta(int Id, string Nome, string Setor)
{
    public static SolicitanteResposta De(Solicitante solicitante) =>
        new(solicitante.Id, solicitante.Nome, solicitante.Setor);
}
```

O método `De` converte a entidade no DTO. No controller ele aparece com LINQ: `ListarSolicitantes().Select(SolicitanteResposta.De).ToList()` na etapa 2 (na etapa 3, `solicitantes.Select(SolicitanteResposta.De).ToList()`, depois de buscar no banco). O `Select` transforma cada item da lista, como o `->map()` das Collections do Laravel.

### Injeção de dependência e `AddSingleton`

O controller não cria o armazenamento com `new`. Ele **pede** no construtor:

```csharp
// ChamadosApiController.cs (etapa 2)
public ChamadosApiController(ChamadosEmMemoria armazenamento)
{
    _armazenamento = armazenamento;
}
```

E o `Program.cs` diz ao ASP.NET Core como entregar isso:

```csharp
// src/Chamados.Web/Program.cs (etapa 2)
builder.Services.AddSingleton<ChamadosEmMemoria>();
```

Isso é **injeção de dependência**: as classes declaram do que precisam, e um "container" monta e entrega. É a mesma ideia do **service container do Laravel**: lá você tipa um parâmetro no construtor do controller e o Laravel injeta; `AddSingleton` equivale ao `$this->app->singleton(...)` de um Service Provider.

O **tempo de vida** importa:

- `AddSingleton`: **uma única instância para o app inteiro**. Foi o que fez os dados em memória sobreviverem de um pedido para o outro (até o app parar).
- `AddScoped`: uma instância **por pedido HTTP**. É o tempo de vida comum para o acesso ao banco com EF Core (assunto da etapa 3).
- `AddTransient`: uma instância nova **cada vez** que alguém pede.

Vantagem prática: na etapa 3, a memória foi trocada pelo banco mudando o que está registrado (`AddDbContext<AppDbContext>`, que é *scoped*) e o que o controller recebe (`AppDbContext banco`). As rotas, os DTOs e os códigos continuaram os mesmos. Veja a [Etapa 3](#etapa-3-banco-de-dados).

### Testar na mão: `Chamados.http` e `curl`

Primeiro, suba o app (comando que está no topo do `Chamados.http`):

```bash
dotnet run --project src/Chamados.Web --urls http://localhost:5080
```

**Com o `Chamados.http`:** é um arquivo de texto com pedidos prontos, separados por `###`. No VS Code (extensão REST Client), no Rider ou no Visual Studio, aparece um link "Send Request" em cima de cada um. A variável `@base = http://localhost:5080` evita repetir o endereço. Cada pedido tem um comentário com o código esperado (200, 201, 400, 404, 409, 204), então dá para conferir uma a uma. É o papel que o Postman ou o Insomnia teriam.

**Com `curl`, no terminal** (os mesmos pedidos do arquivo):

```bash
# GET: lista (200)
curl -i http://localhost:5080/api/chamados

# POST: cria (201 + Location)
curl -i -X POST http://localhost:5080/api/chamados \
  -H "Content-Type: application/json" \
  -d '{"titulo":"Monitor piscando","prioridade":"Alta","solicitanteId":2}'

# POST: encerra (200, e 409 se repetir); solução e analista são obrigatórios (sem eles, 400)
curl -i -X POST http://localhost:5080/api/chamados/1/encerrar \
  -H "Content-Type: application/json" \
  -d '{"solucao":"Troquei o cabo USB da impressora e imprimi uma página de teste.","analistaId":1}'

# DELETE: exclui (204)
curl -i -X DELETE http://localhost:5080/api/chamados/2
```

- `-i` mostra o código de status e os cabeçalhos (é onde se vê o `Location`).
- `-X` escolhe o verbo (sem ele, é GET).
- `-H` envia um cabeçalho; `-d` envia o corpo.

### Testes de integração com `WebApplicationFactory`

Os testes da etapa 1 eram **de unidade**: testavam uma classe sozinha. Os da etapa 2 são **de integração**: sobem a aplicação inteira em memória e fazem pedidos HTTP de verdade, passando por rota, validação, controller, domínio e JSON.

```csharp
// tests/Chamados.Testes/ApiChamadosTestes.cs
public class ApiChamadosTestes : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _cliente;

    public ApiChamadosTestes(WebApplicationFactory<Program> fabrica)
    {
        _cliente = fabrica.CreateClient();
    }

    [Fact]
    public async Task BuscarPorId_Inexistente_Retorna404()
    {
        var resposta = await _cliente.GetAsync($"/api/chamados/{IdInexistente}");

        Assert.Equal(HttpStatusCode.NotFound, resposta.StatusCode);
    }
}
```

- `WebApplicationFactory<Program>` (pacote `Microsoft.AspNetCore.Mvc.Testing`) sobe o app a partir do `Program.cs`, sem abrir porta de rede. `CreateClient()` devolve um `HttpClient` que conversa com ele.
- `IClassFixture<...>`: o xUnit cria **uma** fábrica e a reaproveita em todos os testes da classe (subir o app a cada teste seria lento).
- Para isso funcionar, o `Program.cs` termina com `public partial class Program { }`, que deixa a classe `Program` visível para o projeto de testes.
- **Mudou na etapa 3:** os testes de API agora usam `IClassFixture<FabricaDeTestes>`, uma classe que herda de `WebApplicationFactory<Program>` e troca o banco por um SQLite temporário (veja a Etapa 3).
- `async` / `await` / `Task`: pedidos HTTP demoram, então os métodos são **assíncronos**. `await` espera a resposta sem travar o programa. Por isso os testes retornam `async Task` em vez de `void`.
- `PostAsJsonAsync(url, new { titulo, prioridade = "Alta", ... })`: envia um objeto como JSON. O `new { ... }` cria um *objeto anônimo*, sem precisar declarar uma classe.
- `ReadFromJsonAsync<JsonElement>()` lê a resposta, e `corpo.GetProperty("situacao").GetString()` pega um campo.

Como a mesma aplicação é usada por todos os testes da classe, **cada teste cria os próprios dados** (o método auxiliar `CriarChamado()`), para a ordem dos testes não importar. Os testes de erro usam um Id que não existe (`IdInexistente = 99999`).

O que os testes cobrem (os nomes seguem `Acao_Cenario_Resultado`):

- `ApiChamadosTestes.cs`: listar (200); criar válido (201, `Aberto`, `Location`); criar sem título, sem solicitante ou com solicitante inexistente (400); buscar existente (200) e inexistente (404); editar aberto (200); encerrar (200 com `dataEncerramento`), encerrar de novo (409), encerrar inexistente (404); editar encerrado (409); iniciar atendimento duas vezes (200 e depois 409); excluir (204 e depois 404 ao buscar).
- `ApiSolicitantesTestes.cs`: listar (200); criar e buscar (201/200); criar sem nome (400); editar existente (200) e inexistente (404); excluir sem chamados (204) e com chamados (409).

Os testes de solicitante com chamados e de `Listar` dependem dos dados fictícios iniciais (o solicitante 1 tem chamados).

### Decisões de implementação (não vieram do enunciado)

1. **A rota `POST api/chamados/{id}/iniciar-atendimento`**: expõe na API o método `IniciarAtendimento` (hoje com corpo `{"analistaId": 1}`), que já era um acréscimo da etapa 1.
2. **O 409 ao excluir um solicitante que tem chamados**: o enunciado não fala de excluir solicitante. A decisão foi barrar, porque apagar deixaria chamados apontando para um solicitante que não existe (comentário em `SolicitantesApiController.cs`).

Também foram escolhas de implementação, sem vir do enunciado: os limites de tamanho (100 caracteres para título, nome e setor; 2000 para a descrição; hoje na classe `Limites`, em `src/Chamados.Dominio/Limites.cs`).

### Perguntas de entrevista (etapa 2)

**1. Qual a diferença entre os códigos 400, 404 e 409? Dê um exemplo de cada no projeto.**

> 400 Bad Request: o pedido tem dado inválido, como criar um chamado com título vazio. 404 Not Found: o recurso da URL não existe, como `GET api/chamados/99999`. 409 Conflict: o pedido é válido, mas conflita com o estado atual do recurso, como encerrar um chamado que já está encerrado ou excluir um solicitante que ainda tem chamados.

**2. O que acontece quando alguém faz `POST api/chamados` com dados válidos? E o que é o cabeçalho `Location`?**

> O `[ApiController]` lê o JSON, preenche o `NovoChamadoEntrada` e valida as DataAnnotations. Se passar, a action confere se o solicitante existe e cria o `Chamado`, que já nasce Aberto. A resposta é 201 Created, feita com `CreatedAtAction`: o corpo traz o chamado criado (convertido para `ChamadoResposta`), e o cabeçalho `Location` traz o endereço do novo recurso, como `/api/chamados/7`, para o cliente saber onde buscá-lo.

**3. O que é injeção de dependência e o que muda entre `AddSingleton` e `AddScoped`?**

> Em vez de a classe criar com `new` o que ela usa, ela recebe pelo construtor, e o container do ASP.NET Core monta e entrega, como o service container do Laravel. Isso facilita trocar a implementação e testar. `AddSingleton` cria uma única instância para o app inteiro: na etapa 2 foi o que manteve os dados em memória entre um pedido e outro. `AddScoped` cria uma instância por pedido HTTP, que é o comum para o acesso ao banco com EF Core.

---

## Etapa 3: Banco de dados

Arquivos desta etapa:

- `src/Chamados.Web/Dados/AppDbContext.cs`: a "porta" para o banco: tabelas, relação, enums como texto e a consulta com SQL puro.
- `src/Chamados.Web/Dados/DadosIniciais.cs`: o seed (dados fictícios iniciais).
- `src/Chamados.Web/Migrations/`: a migration `Inicial` (`20261217002012_Inicial.cs`), o `.Designer.cs` dela e o `AppDbContextModelSnapshot.cs`.
- `src/Chamados.Web/appsettings.json`: a connection string.
- `src/Chamados.Web/Program.cs`: registro do `AppDbContext` e `Database.Migrate()`.
- `dotnet-tools.json` (na raiz): a ferramenta `dotnet-ef`.
- `sql/consultas.sql`: consultas em SQL puro para estudar.
- `src/Chamados.Web/Controllers/Api/*ApiController.cs`: agora usam o banco.
- `tests/Chamados.Testes/FabricaDeTestes.cs` e `BancoTestes.cs`: testes com banco temporário.

Na etapa 2, os dados ficavam na memória e sumiam ao parar o app. Agora ficam num arquivo SQLite, `chamados.db`, e **continuam lá depois de reiniciar**.

### ORM e Entity Framework Core

Um **ORM** (Object-Relational Mapper) faz a ponte entre **objetos** do código e **tabelas** do banco: você trabalha com `Chamado` e `Solicitante`, e ele gera o SQL (`SELECT`, `INSERT`, `UPDATE`, `DELETE`).

O **Entity Framework Core (EF Core)** é o ORM oficial do .NET. Você já usou um ORM: o **Eloquent** do Laravel. Diferenças que ajudam a entender:

| | Eloquent (Laravel) | EF Core (este projeto) |
|---|---|---|
| Onde ficam as colunas | o Model não lista as colunas; elas vêm da tabela | as propriedades da classe C# (`Titulo`, `Situacao`...) são as colunas |
| Quem conversa com o banco | o próprio Model (`$chamado->save()`) | uma classe separada, o `DbContext` (`_banco.SaveChangesAsync()`) |
| Consultas | `Chamado::where('situacao', 'Aberto')->get()` | LINQ: `_banco.Chamados.Where(c => c.Situacao == Situacao.Aberto).ToListAsync()` |
| Migrations | escritas por você | **geradas** a partir das classes (`dotnet ef migrations add`) |

Isso é importante: as classes `Chamado` e `Solicitante` (etapa 1) **não sabem nada de banco**. Quem sabe é o `AppDbContext`.

### `DbContext` e `DbSet`

```csharp
// src/Chamados.Web/Dados/AppDbContext.cs
public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> opcoes) : base(opcoes)
    {
    }

    // DbSet: representa uma tabela. Consultar o DbSet vira um SELECT na tabela.
    public DbSet<Chamado> Chamados => Set<Chamado>();
    public DbSet<Solicitante> Solicitantes => Set<Solicitante>();
    ...
}
```

- **`DbContext`**: abre a conexão, traduz LINQ em SQL e **acompanha os objetos** que você carregou. Quando você chama `SaveChangesAsync()`, ele descobre o que mudou e grava tudo de uma vez.
- **`DbSet<Chamado>`**: representa a tabela `Chamados`. `_banco.Chamados.FindAsync(id)` vira um `SELECT ... WHERE Id = @id`; `_banco.Chamados.Add(chamado)` prepara um `INSERT`; `Remove` prepara um `DELETE`.
- O construtor recebe as **opções** (qual banco, qual connection string). Quem preenche isso é o `Program.cs`.

Como fica uma action com o banco:

```csharp
// src/Chamados.Web/Controllers/Api/ChamadosApiController.cs, action Encerrar
var chamado = await _banco.Chamados.FindAsync(id);   // SELECT
if (chamado is null)
{
    return Erro(MensagensDaApi.ChamadoNaoEncontrado, StatusCodes.Status404NotFound);
}

try
{
    chamado.Encerrar(entrada.Solucao!); // regra do domínio (etapa 1)
    await _banco.SaveChangesAsync();    // UPDATE só das colunas que mudaram
    return ChamadoResposta.De(chamado);
}
```

Repare: o controller **não escreve UPDATE**. Ele chama o método do domínio (`Encerrar(solucao, analistaId)`, que confere as regras e muda `Situacao`, `DataEncerramento` e `Solucao`), e o EF percebe o que mudou. No `Criar`, depois do `SaveChangesAsync()`, o banco gera o Id e o EF coloca em `chamado.Id` (comentário no código), que é usado no `CreatedAtAction`.

### Injeção do `DbContext` (Scoped) e a connection string

```csharp
// src/Chamados.Web/Program.cs
builder.Services.AddDbContext<AppDbContext>(opcoes =>
    opcoes.UseSqlite(builder.Configuration.GetConnectionString("Chamados")));
```

```json
// src/Chamados.Web/appsettings.json
"ConnectionStrings": {
  "Chamados": "Data Source=chamados.db"
}
```

- `AddDbContext` registra o `AppDbContext` com tempo de vida **scoped**: **um `AppDbContext` novo para cada pedido HTTP** (comentário no `Program.cs`). Na etapa 2 era `AddSingleton` (uma instância para o app todo). Para o banco, *scoped* é o certo: cada pedido tem o seu "acompanhamento" de objetos, que é descartado no fim.
- O controller continua pedindo pelo construtor: `public ChamadosApiController(AppDbContext banco)`.
- **Connection string** é o texto que diz como conectar no banco. No SQLite é só o caminho do arquivo: `Data Source=chamados.db`. `GetConnectionString("Chamados")` lê a chave `ConnectionStrings:Chamados` do `appsettings.json` (parecido com o `.env` + `config/database.php` do Laravel).
- O `.gitignore` ignora `*.db`, então o arquivo do banco não vai para o GitHub.

### Relação 1:N: um solicitante tem vários chamados

No domínio (etapa 1) a relação já estava nas classes:

```csharp
// Solicitante.cs
public List<Chamado> Chamados { get; private set; } = new();

// Chamado.cs
public int SolicitanteId { get; private set; }
public Solicitante? Solicitante { get; private set; }
```

- `SolicitanteId` vira a **chave estrangeira** (FK) na tabela `Chamados`.
- `Chamado.Solicitante` e `Solicitante.Chamados` são **propriedades de navegação**: deixam ir de um objeto ao outro (`chamado.Solicitante.Nome`), sem virar coluna. No Eloquent, seria o `belongsTo` e o `hasMany`.

No `AppDbContext`, a relação é descrita assim:

```csharp
// src/Chamados.Web/Dados/AppDbContext.cs, OnModelCreating
solicitante.HasMany(s => s.Chamados)
    .WithOne(c => c.Solicitante)
    .HasForeignKey(c => c.SolicitanteId)
    .OnDelete(DeleteBehavior.Restrict);
```

Leia em voz alta: "um solicitante **tem muitos** chamados; cada chamado **tem um** solicitante; a chave estrangeira é `SolicitanteId`; ao apagar, **restringir**".

**`OnDelete(DeleteBehavior.Restrict)`**: o banco **não deixa** apagar um solicitante que ainda tem chamados. (A alternativa `Cascade` apagaria os chamados junto, o que seria perigoso num sistema de chamados.) Na migration, isso aparece como `onDelete: ReferentialAction.Restrict`.

Agora existem **duas proteções** para "excluir solicitante com chamados":

1. A API confere antes (`await _banco.Chamados.AnyAsync(c => c.SolicitanteId == id)`) e responde **409** com mensagem clara.
2. A FK com `Restrict` barra no banco, mesmo que alguém pule a API. O teste `ExcluirSolicitanteComChamados_DiretoNoBanco_ChaveEstrangeiraImpede` (em `BancoTestes.cs`) prova isso: remove direto pelo `DbContext` e espera `DbUpdateException`.

O comentário no `SolicitantesApiController` explica por que a conferência da API existe mesmo com a FK: "para responder 409 com uma mensagem clara, em vez de um erro 500".

O `OnModelCreating` também define tamanhos (`HasMaxLength`) e obrigatórios (`IsRequired`), usando as mesmas constantes da classe `Limites` (`src/Chamados.Dominio/Limites.cs`) que os DTOs da API usam. Assim, o tamanho da coluna e a validação nunca divergem.

### Enums gravados como texto

```csharp
// AppDbContext.cs
chamado.Property(c => c.Prioridade).HasConversion<string>().HasMaxLength(TamanhoMaximoDoEnum);
chamado.Property(c => c.Situacao).HasConversion<string>().HasMaxLength(TamanhoMaximoDoEnum);
```

Por padrão, o EF gravaria o enum como número (`2`). Com `HasConversion<string>()`, grava `'Alta'`, `'Encerrado'`. Fica fácil ler o banco e escrever SQL à mão (`WHERE Situacao <> 'Encerrado'`). `TamanhoMaximoDoEnum = 20` porque o maior valor, `"EmAndamento"`, tem 11 letras. É a mesma ideia do `JsonStringEnumConverter` da etapa 2, só que para o banco.

### Migrations

Uma **migration** é um "passo" de mudança no banco, guardado como código: criar tabela, adicionar coluna etc. Assim, o banco de qualquer pessoa pode ser montado igual, rodando os passos em ordem. É o mesmo conceito das migrations do Laravel. A diferença: no Laravel você **escreve** a migration; no EF Core ela é **gerada** comparando as classes com o último "retrato" do banco (`AppDbContextModelSnapshot.cs`).

A migration `Inicial` (`src/Chamados.Web/Migrations/20261217002012_Inicial.cs`) tem:

- `Up()`: cria as tabelas `Solicitantes` e `Chamados`, a FK `FK_Chamados_Solicitantes_SolicitanteId`, um índice em `SolicitanteId` e insere os dados do seed.
- `Down()`: desfaz (apaga as tabelas).

Um trecho:

```csharp
Prioridade = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
DataEncerramento = table.Column<DateTime>(type: "TEXT", nullable: true),
SolicitanteId = table.Column<int>(type: "INTEGER", nullable: false)
```

Repare que, no SQLite, texto e datas viram `TEXT`, e números viram `INTEGER`.

O EF anota numa tabela chamada `__EFMigrationsHistory` quais migrations já rodaram (o Laravel faz o mesmo com a tabela `migrations`).

**Comandos** (a ferramenta `dotnet-ef` está fixada como ferramenta local em `dotnet-tools.json`, versão 10.0.16; `dotnet tool restore` instala):

| EF Core | Laravel | O que faz |
|---|---|---|
| `dotnet ef migrations add NomeDaMudanca --project src/Chamados.Web` | `php artisan make:migration` | gera uma migration nova a partir das mudanças nas classes |
| `dotnet ef database update --project src/Chamados.Web` | `php artisan migrate` | aplica as migrations pendentes no banco |

**`Database.Migrate()` ao iniciar:**

```csharp
// src/Chamados.Web/Program.cs
using (var escopo = app.Services.CreateScope())
{
    escopo.ServiceProvider.GetRequiredService<AppDbContext>().Database.Migrate();
}
```

Ao subir, o app aplica as migrations pendentes: cria o `chamados.db` e as tabelas se ainda não existirem. Assim ninguém esquece o `database update`. Precisa do `CreateScope()` porque o `AppDbContext` é *scoped* e, nesse ponto, ainda não existe um pedido HTTP. O comentário no código avisa: é bom para estudo, mas em empresa costuma-se aplicar migrations num passo separado do deploy.

### Seed com `HasData`

O **seed** são os dados fictícios para o banco não começar vazio (como os *seeders* do Laravel). Está em `src/Chamados.Web/Dados/DadosIniciais.cs`:

| Id | Solicitante | Setor |
|---|---|---|
| 1 | Ana Souza | Financeiro |
| 2 | Carlos Lima | Recursos Humanos |
| 3 | Marina Alves | Compras |

| Id | Título | Prioridade | Situação | Solicitante |
|---|---|---|---|---|
| 1 | Impressora não imprime | Media | Aberto | 1 (Ana) |
| 2 | Sem acesso ao e-mail | Alta | EmAndamento | 2 (Carlos) |
| 3 | Instalar leitor de PDF | Baixa | Encerrado | 1 (Ana) |

A **Marina não tem chamados de propósito**: ela é o exemplo do INNER x LEFT JOIN.

Detalhes do `HasData`, explicados nos comentários do arquivo:

- Os dados **entram na própria migration** (os `InsertData` do `Up()`), então qualquer um que aplique a migration recebe os mesmos registros, com os mesmos Ids. No Laravel, seeders rodam à parte (`php artisan db:seed`).
- Os valores precisam ser **fixos**: por isso as datas são escritas à mão (`new DateTime(2026, 12, 1, 9, 0, 0)`) e não `DateTime.Now`.
- Usa **objetos anônimos** (`new { Id = 1, Nome = "Ana Souza", ... }`) porque as propriedades do domínio têm `private set`; o EF preenche as colunas pelo nome.

### `async` / `await` e `SaveChangesAsync`

Na etapa 3, as actions viraram assíncronas:

```csharp
// ChamadosApiController.cs
[HttpGet]
public async Task<ActionResult<List<ChamadoResposta>>> Listar()
{
    var chamados = await _banco.Chamados.OrderBy(c => c.Id).ToListAsync();
    return chamados.Select(ChamadoResposta.De).ToList();
}
```

- Ir ao banco demora. Com `await`, **enquanto espera o banco, a thread fica livre para atender outro pedido** (comentário no topo do controller). Sem isso, a thread ficaria parada esperando.
- Os métodos do EF que vão ao banco terminam em `Async`: `ToListAsync`, `FindAsync`, `AnyAsync`, `SaveChangesAsync`.
- Por isso a action devolve `Task<...>` e tem `async` na assinatura. (Você já viu isso nos testes de integração da etapa 2.)
- Repare na ordem: `OrderBy` vem **antes** do `ToListAsync`, então vira `ORDER BY` no SQL. O `Select(ChamadoResposta.De)` vem **depois**, e roda em memória sobre a lista já carregada.

### SQL puro: `sql/consultas.sql`

O arquivo `sql/consultas.sql` tem 6 consultas para rodar direto no banco (por exemplo, `sqlite3 src/Chamados.Web/chamados.db` e colar a consulta). Lembre que `Prioridade` e `Situacao` estão gravadas como texto.

**1) SELECT + ORDER BY**: lista os chamados, só com algumas colunas, do mais novo para o mais antigo.

```sql
SELECT Id, Titulo, Prioridade, Situacao, DataAbertura
FROM Chamados
ORDER BY DataAbertura DESC;
```

Com o seed, vem 3, 2, 1 (as datas de abertura são 03/12, 02/12 e 01/12).

**2) WHERE**: só os não encerrados (`<>` é "diferente de").

```sql
SELECT Id, Titulo, Situacao
FROM Chamados
WHERE Situacao <> 'Encerrado';
```

Com o seed: "Impressora não imprime" (Aberto) e "Sem acesso ao e-mail" (EmAndamento).

**3) GROUP BY**: quantos chamados por prioridade.

```sql
SELECT Prioridade, COUNT(*) AS Quantidade
FROM Chamados
GROUP BY Prioridade
ORDER BY Quantidade DESC;
```

O `GROUP BY` junta as linhas com a mesma `Prioridade`, e o `COUNT(*)` conta cada grupo. Resultado obtido pelo revisor:

| Prioridade | Quantidade |
|---|---|
| Media | 1 |
| Baixa | 1 |
| Alta | 1 |

Como todas empatam em 1, a ordem entre elas não é garantida. Prioridade sem chamado não aparece. É a mesma consulta do `ContarPorPrioridade` em LINQ, da etapa 1.

**4) INNER JOIN**: cada chamado com o nome e o setor de quem abriu.

```sql
SELECT c.Id, c.Titulo, s.Nome AS Solicitante, s.Setor
FROM Chamados c
INNER JOIN Solicitantes s ON s.Id = c.SolicitanteId
ORDER BY c.Id;
```

- `c` e `s` são **apelidos** das tabelas, para escrever menos.
- `ON s.Id = c.SolicitanteId` é a condição que liga as duas tabelas (a FK).

Resultado (o revisor obteve Impressora/Ana, E-mail/Carlos, Leitor PDF/Ana; títulos e setores completos conforme o seed):

| Id | Titulo | Solicitante | Setor |
|---|---|---|---|
| 1 | Impressora não imprime | Ana Souza | Financeiro |
| 2 | Sem acesso ao e-mail | Carlos Lima | Recursos Humanos |
| 3 | Instalar leitor de PDF | Ana Souza | Financeiro |

**A Marina não aparece**: o INNER JOIN só traz linhas que têm par **nas duas** tabelas, e ela não tem nenhum chamado.

**5) LEFT JOIN + GROUP BY**: todos os solicitantes, com a quantidade de chamados de cada um.

```sql
SELECT s.Nome, s.Setor, COUNT(c.Id) AS QuantidadeDeChamados
FROM Solicitantes s
LEFT JOIN Chamados c ON c.SolicitanteId = s.Id
GROUP BY s.Id, s.Nome, s.Setor
ORDER BY s.Nome;
```

Resultado obtido pelo revisor (setores conforme o seed):

| Nome | Setor | QuantidadeDeChamados |
|---|---|---|
| Ana Souza | Financeiro | 2 |
| Carlos Lima | Recursos Humanos | 1 |
| Marina Alves | Compras | 0 |

- O LEFT JOIN traz **todas** as linhas da tabela da **esquerda** (`Solicitantes`, a que está no `FROM`), mesmo sem par.
- Para a Marina, as colunas de `Chamados` vêm `NULL`.
- `COUNT(c.Id)` **não conta `NULL`**, por isso ela aparece com **0**. (Com `COUNT(*)`, ela apareceria com 1, porque a linha existe; detalhe clássico de entrevista.)

**6) LEFT JOIN + `IS NULL`**: só quem nunca abriu chamado.

```sql
SELECT s.Nome, s.Setor
FROM Solicitantes s
LEFT JOIN Chamados c ON c.SolicitanteId = s.Id
WHERE c.Id IS NULL;
```

Resultado: `Marina Alves | Compras`. Truque útil: "LEFT JOIN + `IS NULL`" encontra o que **não tem** par. Repare que é `IS NULL`, não `= NULL` (`= NULL` nunca é verdadeiro em SQL).

#### INNER JOIN x LEFT JOIN, resumido

Pense nos solicitantes como uma lista de pessoas e nos chamados como os tickets do GLPI:

- **INNER JOIN**: "me mostre os **chamados** com o dono de cada um". Só aparece quem tem par dos dois lados. Quem nunca abriu chamado some.
- **LEFT JOIN**: "me mostre **todos os solicitantes** e, se tiverem, os chamados deles". Ninguém da tabela da esquerda some; onde não há par, vem `NULL`.

| Solicitante | Aparece no INNER JOIN? | Aparece no LEFT JOIN? |
|---|---|---|
| Ana Souza (2 chamados) | sim, em 2 linhas | sim |
| Carlos Lima (1 chamado) | sim, em 1 linha | sim |
| Marina Alves (0 chamados) | **não** | **sim**, com `NULL` (e contagem 0) |

### SQL injection, `FromSql` x `FromSqlRaw`

**SQL injection** acontece quando um texto digitado pelo usuário é **colado** dentro do comando SQL e acaba mudando o comando. Exemplo do comentário no `AppDbContext.cs`: se a situação digitada for `Aberto' OR '1'='1` e ela for colada no texto, o SQL vira:

```sql
SELECT * FROM Chamados WHERE Situacao = 'Aberto' OR '1'='1'   -- devolve tudo
```

O `'1'='1'` é sempre verdadeiro, então a consulta devolve **todos** os chamados. Com outros textos, daria para apagar tabelas ou ler dados de outros usuários.

O projeto tem uma consulta em **SQL puro** justamente para mostrar o jeito seguro:

```csharp
// src/Chamados.Web/Dados/AppDbContext.cs
public IQueryable<Chamado> ChamadosPorSituacao(string situacao)
{
    return Chamados.FromSql($"SELECT * FROM Chamados WHERE Situacao = {situacao}");
}
```

- `FromSql` com `$"..."` (interpolação) **parece** que cola o valor, mas **não cola**: o EF troca `{situacao}` por um **parâmetro** (`@p0`) e manda o valor separado. O banco trata o valor só como dado, nunca como comando.
- O jeito **vulnerável**, citado no comentário (e que o projeto **não usa**), é concatenar o texto:

```csharp
// NÃO FAÇA ISSO (exemplo do comentário em AppDbContext.cs)
FromSqlRaw("... = '" + situacao + "'")
```

No PHP é a mesma lição: `DB::select("... WHERE situacao = ?", [$situacao])` (com parâmetro) é seguro; colar `$situacao` dentro da string não é. O Eloquent também usa parâmetros por baixo.

**O teste que prova** (`tests/Chamados.Testes/BancoTestes.cs`):

```csharp
[Fact]
public void ChamadosPorSituacao_ComTextoDeSqlInjection_NaoDevolveNada()
{
    ...
    // Se o texto fosse colado no SQL, "OR '1'='1'" devolveria todos os chamados.
    // Como FromSql usa parâmetro, o banco procura uma situação com esse nome estranho e não acha.
    var resultado = banco.ChamadosPorSituacao("Aberto' OR '1'='1").ToList();

    Assert.Empty(resultado);
    Assert.NotEmpty(banco.ChamadosPorSituacao(nameof(Situacao.Aberto)).ToList());
}
```

A segunda verificação é importante: prova que a consulta **funciona** com um valor normal. Sem ela, o teste passaria mesmo se a consulta nunca devolvesse nada.

**A rota que usa essa consulta** (acréscimo desta etapa): `GET api/chamados/por-situacao/{situacao}`.

```csharp
// ChamadosApiController.cs, action ListarPorSituacao (código atual)
// LeitorDeEnum: aceita o nome sem diferenciar maiúsculas e recusa números ("7").
// É a mesma regra da prioridade nos DTOs.
if (!LeitorDeEnum.TentarLer<Situacao>(situacao, out var situacaoEscolhida))
{
    return Erro(MensagensDaApi.SituacaoInvalida, StatusCodes.Status400BadRequest);
}

var chamados = await _banco.ChamadosPorSituacao(situacaoEscolhida.ToString())
    .OrderBy(c => c.Id)
    .ToListAsync();
```

Aqui há **duas** camadas de defesa: primeiro o texto da URL é validado pelo `LeitorDeEnum` (o mesmo da prioridade, explicado na Etapa 2): se não for `Aberto`, `EmAndamento` ou `Encerrado`, em qualquer combinação de maiúsculas, ou se for um número, responde 400; depois, a consulta usa parâmetro. (Na versão aprovada na etapa 3, essa conferência usava `Enum.TryParse` + `Enum.IsDefined`; o `LeitorDeEnum` a substituiu na etapa 4.) E repare que dá para continuar com LINQ (`.OrderBy`) depois do `FromSql`.

### Erro inesperado: 500 sem stack trace

Também nesta etapa, o `Program.cs` passou a tratar erros inesperados nas rotas `/api`: viram **500** em formato ProblemDetails, com a mensagem `MensagensDaApi.ErroInesperado` ("Ocorreu um erro inesperado. Tente de novo mais tarde.") e **sem stack trace** para o cliente (o erro completo fica no log do servidor). O teste `ErroInesperadoNaApi_Retorna500ProblemDetailsSemStackTrace` apaga a tabela `Chamados` de propósito e confere que a resposta é 500, `application/problem+json`, com a mensagem em português e sem `SqliteException` nem linhas `" at "` no corpo.

### Testes com um SQLite temporário

Os testes **não** usam o `chamados.db` de verdade. `tests/Chamados.Testes/FabricaDeTestes.cs` herda de `WebApplicationFactory<Program>` e troca a connection string:

```csharp
private readonly string _arquivoDoBanco =
    Path.Combine(Path.GetTempPath(), $"chamados-teste-{Guid.NewGuid()}.db");

protected override void ConfigureWebHost(IWebHostBuilder builder)
{
    // Troca a connection string do appsettings.json só durante o teste.
    builder.UseSetting("ConnectionStrings:Chamados", $"Data Source={_arquivoDoBanco}");
}
```

Por quê:

- **Não estragar os seus dados**: os testes criam, editam e apagam à vontade.
- **Começar sempre igual**: cada fábrica tem um arquivo novo (nome com `Guid`, um identificador aleatório). Ao subir, o `Database.Migrate()` do `Program.cs` cria as tabelas e o seed, então todo teste parte dos mesmos dados.
- **Usar o banco de verdade**: é SQLite real, então a FK com `Restrict` e o SQL do `FromSql` são testados de fato.
- No fim, o `Dispose` fecha as conexões (`SqliteConnection.ClearAllPools()`) e apaga o arquivo.

Os testes de API (`ApiChamadosTestes`, `ApiSolicitantesTestes`) usam `IClassFixture<FabricaDeTestes>`: um banco por classe. Os de `BancoTestes` criam **uma fábrica por teste** (`using var fabrica = new FabricaDeTestes();`), porque alguns alteram o banco de propósito (como apagar a tabela). Para pegar o `AppDbContext` fora de um pedido HTTP, eles criam um escopo: `fabrica.Services.CreateScope()`.

O teste `Seed_TemSolicitanteSemChamados`, também em `BancoTestes`, garante que o seed continua tendo um solicitante sem chamados (o 3, a Marina), do qual o exemplo do LEFT JOIN depende.

### O que mudaria com SQL Server

Em empresas que usam .NET, o mais comum é o **SQL Server**. O comentário no `AppDbContext.cs` e no `Program.cs` resume o que mudaria:

| | Este projeto (SQLite) | Com SQL Server |
|---|---|---|
| Pacote NuGet | `Microsoft.EntityFrameworkCore.Sqlite` | `Microsoft.EntityFrameworkCore.SqlServer` |
| `Program.cs` | `opcoes.UseSqlite(...)` | `opcoes.UseSqlServer(...)` |
| Connection string | `Data Source=chamados.db` (um arquivo) | algo como `Server=...;Database=Chamados;Trusted_Connection=True;` |
| Servidor | nenhum: o banco é um arquivo | precisa de um servidor SQL Server instalado e rodando (ou em outra máquina) |
| Tipos das colunas | `TEXT` e `INTEGER` | tipos próprios, como `nvarchar(100)`, `int`, `datetime2` |
| Migrations | a `Inicial` atual | **geradas de novo**, porque os tipos das colunas mudam |

O resto (classes do domínio, controllers, LINQ, `FromSql` com parâmetro) continua igual: essa é a vantagem do ORM. O SQL das consultas de estudo também é praticamente o mesmo (com diferenças pequenas de dialeto, como `TOP 10` no SQL Server em vez de `LIMIT 10`). Com SQL Server, a connection string costuma ter usuário e senha, e aí ela **não pode ir para o GitHub** (variável de ambiente ou *user secrets*).

### Decisões de implementação nesta etapa (não vieram do enunciado)

- A rota `GET api/chamados/por-situacao/{situacao}`, criada para mostrar SQL puro com parâmetro.
- O método `Solicitante.Alterar(nome, setor)` no domínio, usado pelo `PUT api/solicitantes/{id}`, com a mesma validação de nome do construtor.
- O tratamento de erro 500 em ProblemDetails, com mensagem em português.
- `Database.Migrate()` ao iniciar o app.

### Temas para estudar

**1. Datas sem fuso no SQLite.** O SQLite não tem tipo de data: o EF grava o `DateTime` como `TEXT`, **sem fuso horário**. O domínio usa `DateTime.Now` (horário local). Consequência: logo depois de criar ou encerrar um chamado, a resposta usa o objeto que ainda está na memória, e o JSON pode trazer a data com o fuso (por exemplo, `-03:00` no fim). Quando o chamado é lido de novo do banco (por exemplo, depois de reiniciar o app), a data volta **sem** fuso. O mesmo chamado pode aparecer com dois formatos de data. Para estudar: `DateTime.Now` x `DateTime.UtcNow`, a propriedade `DateTime.Kind` e o tipo `DateTimeOffset`. (Os detalhes do formato não foram conferidos neste guia; vale testar com `curl` antes e depois de reiniciar.)

**2. Controllers usando o `DbContext` direto, sem repositório.** Os controllers recebem o `AppDbContext` e consultam direto (`_banco.Chamados.FindAsync(id)`). Foi uma **escolha consciente**: o enunciado pede código simples e diz para não usar "padrão repositório sem necessidade". O `DbContext` já faz o papel de repositório (o `DbSet`) e de "unidade de trabalho" (o `SaveChanges`). Numa entrevista, saiba explicar o outro lado: em sistemas maiores, é comum colocar uma camada de serviço ou repositório entre o controller e o banco, para reaproveitar consultas e facilitar testes com dados falsos. Aqui, os testes usam um SQLite temporário real, então essa camada não fez falta.

### Perguntas de entrevista (etapa 3)

**1. Qual a diferença entre INNER JOIN e LEFT JOIN? Dê um exemplo do projeto.**

> O INNER JOIN só traz as linhas que têm correspondência nas duas tabelas. O LEFT JOIN traz todas as linhas da tabela da esquerda, mesmo sem correspondência; nesse caso, as colunas da direita vêm NULL. No projeto, a Marina Alves é uma solicitante sem chamados: no `Chamados INNER JOIN Solicitantes` ela não aparece; no `Solicitantes LEFT JOIN Chamados` ela aparece, e com `COUNT(c.Id)` fica com 0 chamados, porque o COUNT de coluna não conta NULL. Com `LEFT JOIN ... WHERE c.Id IS NULL`, dá para listar só quem nunca abriu chamado.

**2. O que é uma migration e como ela é aplicada neste projeto?**

> É um passo de mudança no banco guardado como código, para montar o banco igual em qualquer máquina, como as migrations do Laravel. No EF Core ela é gerada com `dotnet ef migrations add`, comparando as classes com o último snapshot, e aplicada com `dotnet ef database update`. Neste projeto, o `Program.cs` também chama `Database.Migrate()` ao iniciar, então o banco e o seed são criados sozinhos. O EF registra o que já rodou na tabela `__EFMigrationsHistory`.

**3. O que é SQL injection e como o projeto se protege?**

> É quando um texto do usuário é colado dentro do SQL e muda o comando. Por exemplo, `Aberto' OR '1'='1` faria um WHERE devolver todos os registros. O projeto usa consultas com parâmetros: o LINQ do EF já gera SQL parametrizado, e a única consulta em SQL puro usa `FromSql` com interpolação, que transforma `{situacao}` em parâmetro, em vez de `FromSqlRaw` com o texto concatenado. Um teste em `BancoTestes.cs` passa exatamente esse texto malicioso e confere que nada volta. Além disso, a rota valida o texto contra o enum antes de consultar.

---

## Etapa 4: Telas com MVC

Arquivos desta etapa:

- `src/Chamados.Web/Controllers/ChamadosController.cs`: o controller das telas.
- `src/Chamados.Web/ViewModels/`: `ChamadoFormulario.cs` (formulário de criar/editar), `ListaDeChamados.cs` (tela de lista) e `TextosDaTela.cs` (textos das telas).
- `src/Chamados.Web/Views/Chamados/`: `Index`, `Detalhes`, `Criar`, `Editar`, `Encerrar` e as parciais `_Formulario` e `_Etiquetas` (`.cshtml`).
- `src/Chamados.Web/Views/Shared/_Layout.cshtml`: a "moldura" de todas as páginas. `Views/_ViewStart.cshtml` escolhe esse layout, e `Views/_ViewImports.cshtml` traz os `@using` e liga os tag helpers.
- `src/Chamados.Web/Views/Shared/_ValidationScriptsPartial.cshtml`: os scripts de validação no navegador.
- `src/Chamados.Web/wwwroot/css/site.css`: o CSS próprio.
- `src/Chamados.Web/LeitorDeEnum.cs` e `NomeDoEnumAttribute.cs`: a regra única para ler prioridade e situação (vista na Etapa 2).
- `src/Chamados.Web/Program.cs`: a rota padrão e as mensagens do model binding em português.
- `tests/Chamados.Testes/TelasChamadosTestes.cs`: testes de integração das telas.

> **Como as telas foram testadas:** só com `curl` e com os testes de integração (que pedem as páginas e conferem o HTML). **Ninguém abriu as telas num navegador.** A validação no navegador (jQuery Validation) e a aparência do CSS, por exemplo, não foram vistas funcionando. Vale abrir `dotnet run --project src/Chamados.Web` e clicar em tudo antes de mostrar o projeto.

> A coluna "Tempo" da lista e o item "Tempo" dos detalhes vieram depois, na Etapa 5 (chamado 02). Os trechos abaixo já mostram o código atual.

### O que é MVC

**MVC** (Model, View, Controller) é um jeito de organizar um sistema com telas em três papéis:

- **Model**: os dados e as regras. Aqui: `Chamado` e `Solicitante` (domínio), o `AppDbContext` (banco) e os ViewModels.
- **View**: o que o usuário vê, o HTML. Aqui: os arquivos `.cshtml` em `Views/Chamados`.
- **Controller**: recebe o clique (o pedido HTTP), conversa com o Model e escolhe qual View mostrar. Aqui: `ChamadosController`.

Exemplo do dia a dia, no atendimento: o **usuário** (que olha a View) fala com o **atendente** (o Controller), que consulta o **sistema e as regras da empresa** (o Model) e devolve a resposta pronta. O usuário nunca mexe direto no sistema; o atendente não guarda os dados; e as regras não sabem como a resposta vai ser mostrada.

O comentário no topo do `ChamadosController.cs` resume isso e a diferença para a API:

- `ChamadosApiController` herda de `ControllerBase` e devolve **JSON**.
- `ChamadosController` herda de **`Controller`** (que tem `View()`, `TempData` etc.) e devolve **páginas HTML**.

Os dois usam o mesmo `AppDbContext` e o mesmo domínio. A regra "chamado encerrado não pode ser editado" continua só em `Chamado.Editar()`; a tela e a API só traduzem a exceção (a API em 409; a tela em mensagem vermelha).

### Comparando com Laravel

| Laravel | ASP.NET Core MVC (este projeto) |
|---|---|
| `routes/web.php` (telas) x `routes/api.php` (JSON) | rota convencional `{controller}/{action}/{id?}` no `Program.cs` (telas) x atributos `[Route("api/...")]` nos controllers de API |
| Blade (`.blade.php`), `{{ $chamado->titulo }}` | Razor (`.cshtml`), `@chamado.Titulo` |
| `@extends('layouts.app')` + `@yield('content')` | `_Layout.cshtml` + `@RenderBody()` |
| `@include('chamados._etiquetas')` | `<partial name="_Etiquetas" model="chamado" />` |
| FormRequest (`rules()`) | ViewModel com DataAnnotations (`[Required]`, `[StringLength]`) + `ModelState.IsValid` |
| `$fillable` / `$guarded` no Model | `[BindNever]` no ViewModel, `[FromRoute]` no parâmetro |
| `@csrf` no formulário + middleware `VerifyCsrfToken` | tag helper `<form asp-action>` gera o token + `[ValidateAntiForgeryToken]` na action |
| `return view('chamados.index', [...])` | `return View(lista);` |
| `return redirect()->route(...)->with('sucesso', '...')` | `TempData[...] = "..."; return RedirectToAction(...)` |

### Rota convencional: `{controller}/{action}/{id?}`

```csharp
// src/Chamados.Web/Program.cs
// Rota das telas MVC: /Chamados/Detalhes/5 -> ChamadosController.Detalhes(5).
// Sem nada no endereço ("/"), abre ChamadosController.Index, a lista de chamados.
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Chamados}/{action=Index}/{id?}")
```

- A URL `/Chamados/Detalhes/5` é quebrada em três partes: **controller** = `Chamados` (a classe `ChamadosController`), **action** = `Detalhes` (o método), **id** = `5` (o parâmetro `int id`).
- `=Chamados` e `=Index` são os **valores padrão**: `/` abre a lista.
- `{id?}`: o `?` diz que o id é opcional (`/Chamados/Criar` não tem id).

É diferente da API (etapa 2), onde cada rota é escrita em cima do método com `[Route]` e `[HttpGet("{id:int}")]`. As telas usam **uma regra geral** para todos os controllers. Como o verbo não está na rota, o `[HttpPost]` em cima do método diz qual action atende o POST: `Criar()` responde ao GET (mostra o formulário) e `Criar(ChamadoFormulario formulario)` com `[HttpPost]` responde ao envio.

**`[ActionName]`:** o C# não deixa dois métodos com o mesmo nome **e** os mesmos parâmetros. O GET `Encerrar(int id)` e o POST precisariam ambos de `(int id)`. Solução no código: o POST se chama `ConfirmarEncerramento`, mas tem `[ActionName(nameof(Encerrar))]`, então a rota continua `/Chamados/Encerrar/5`.

| Verbo | Endereço | Action | O que faz |
|---|---|---|---|
| GET | `/` ou `/Chamados` (`?situacao=...` opcional) | `Index` | lista, com filtro por situação |
| GET | `/Chamados/Detalhes/5` | `Detalhes` | mostra um chamado |
| GET / POST | `/Chamados/Criar` | `Criar` | formulário / grava |
| GET / POST | `/Chamados/Editar/5` | `Editar` | formulário / grava |
| GET / POST | `/Chamados/Encerrar/5` | `Encerrar` / `ConfirmarEncerramento` | página "tem certeza?" / encerra |
| POST | `/Chamados/IniciarAtendimento/5` | `IniciarAtendimento` | Aberto → EmAndamento |

Repare: **mudar dados é sempre POST**. Encerrar tem uma página GET só de confirmação; o comentário diz por quê: "Encerrar muda dados, então nunca acontece num GET (um link ou robô poderia disparar)".

### Razor: o HTML com C# dentro

**Razor** é a linguagem das views (`.cshtml`): HTML normal, e o `@` troca para C#.

```cshtml
@* src/Chamados.Web/Views/Chamados/Index.cshtml (trecho) *@
@model ListaDeChamados

@foreach (var chamado in Model.Chamados)
{
    <tr>
        <td>@chamado.Id</td>
        <td>@chamado.Titulo</td>
        <td>@chamado.Solicitante?.Nome</td>
        <td><partial name="_Etiquetas" model="chamado" /></td>
        <td>@TextosDaTela.Data(chamado.DataAbertura)</td>
        <td class="tempo">@TextosDaTela.TempoEmAberto(chamado, DateTime.Now)</td>
        <td><a asp-action="Detalhes" asp-route-id="@chamado.Id">Ver...</a></td>
    </tr>
}
```

- `@model ListaDeChamados`: o **tipo** do objeto que o controller mandou com `View(lista)`. Dentro da view, ele se chama `Model`. Como é tipado, um erro de digitação (`Model.Chamdos`) dá erro de compilação (no Blade, só daria erro ao abrir a página).
- `@foreach`, `@if`: C# normal no meio do HTML.
- `@chamado.Titulo`: escreve o valor **escapado** (veja XSS abaixo).
- `@* ... *@`: comentário do Razor (não vai para o HTML).

**Tag helpers** são atributos `asp-*` que o Razor transforma em HTML de verdade (ligados pelo `@addTagHelper` do `_ViewImports.cshtml`):

| Tag helper | Onde | Vira |
|---|---|---|
| `asp-action="Detalhes" asp-route-id="@chamado.Id"` | `<a>` | `href="/Chamados/Detalhes/5"`, montado a partir das rotas; se a rota mudar, o link acompanha |
| `asp-controller="Chamados" asp-action="Criar"` | `<a>` no `_Layout` | `href="/Chamados/Criar"` |
| `<form asp-action="Criar" method="post">` | `<form>` | `action="/Chamados/Criar"` **e** o campo escondido `__RequestVerificationToken` |
| `asp-for="Titulo"` | `<input>`, `<label>`, `<select>`, `<textarea>` | `name="Titulo"`, o valor atual, o texto do `<label>` (do `[Display(Name = "Título")]`) e os atributos `data-val-*` de validação |
| `asp-items="Model.Prioridades"` | `<select>` | as `<option>` |
| `asp-validation-for="Titulo"` | `<span>` | a mensagem de erro daquele campo |
| `asp-validation-summary="ModelOnly"` | `<div>` | a lista de erros gerais (os que não são de um campo, como as regras do domínio) |

Exemplo do `_Formulario.cshtml`:

```cshtml
<div class="campo">
    <label asp-for="Titulo"></label>
    <input asp-for="Titulo" />
    <span asp-validation-for="Titulo" class="erro-campo"></span>
</div>
```

**Partial views** são pedaços de HTML reaproveitados (como o `@include` do Blade):

- `_Formulario.cshtml`: os campos Título, Descrição e Prioridade, usados por **Criar** e **Editar**.
- `_Etiquetas.cshtml`: as etiquetas coloridas de situação e prioridade, usadas na lista, nos detalhes e no encerrar. A classe CSS vem do enum: `situacao-@Model.Situacao.ToString().ToLowerInvariant()` vira `situacao-emandamento`.

O **layout** (`_Layout.cshtml`) tem o menu, as mensagens de sucesso/erro, o rodapé ("Projeto de estudo, só com dados fictícios. Roda só neste computador (não tem login).") e o `@RenderBody()`, onde entra cada página. As páginas com formulário preenchem `@section Scripts { ... }`, que o layout coloca no fim com `RenderSectionAsync("Scripts", required: false)`.

### ViewModel x entidade

```csharp
// src/Chamados.Web/ViewModels/ChamadoFormulario.cs (trecho)
public class ChamadoFormulario
{
    [BindNever]
    public int Id { get; set; }

    [Display(Name = "Título")]
    [Required(ErrorMessage = Mensagens.TituloObrigatorio)]
    [StringLength(Limites.TamanhoMaximoDoTitulo, ErrorMessage = TextosDaTela.TextoMuitoLongo)]
    public string? Titulo { get; set; }

    [Display(Name = "Prioridade")]
    [Required(ErrorMessage = TextosDaTela.PrioridadeObrigatoria)]
    [NomeDoEnum<Dominio.Prioridade>(ErrorMessage = TextosDaTela.PrioridadeInvalida)]
    public string? Prioridade { get; set; }

    [Display(Name = "Solicitante")]
    [Required(ErrorMessage = Mensagens.SolicitanteObrigatorio)]
    public int? SolicitanteId { get; set; }

    // Daqui para baixo: dados só para mostrar na tela.
    [ValidateNever]
    public List<SelectListItem> Solicitantes { get; set; } = new();
    ...
}
```

- A **entidade** (`Chamado`) guarda as regras e vai para o banco. Tem `private set`: o formulário não consegue mexer direto nela.
- O **ViewModel** é o "molde do formulário": os campos que a tela mostra e recebe, as validações de tela e as listas dos `<select>`. É o mesmo papel do DTO na API; em telas, o nome comum é ViewModel.
- `[ValidateNever]`: campos que só servem para mostrar (nome do solicitante, listas); o MVC não os valida.
- O mesmo `ChamadoFormulario` serve para Criar e Editar. Na edição, o solicitante não muda (igual à API), então o controller faz `ModelState.Remove(nameof(formulario.SolicitanteId))` para não exigir esse campo.
- O controller converte nos dois sentidos: entidade → ViewModel (`ParaFormulario`, no GET de editar) e ViewModel → domínio (`new Chamado(...)` ou `chamado.Editar(...)`, no POST).

As telas de **Detalhes** e **Encerrar** usam a própria entidade (`@model Chamado`), porque só **mostram** dados e não recebem formulário. A **lista** usa `ListaDeChamados`, que junta os chamados e o filtro escolhido.

### Validação: no navegador e no servidor

**No navegador** (cliente): o `asp-for` gera atributos `data-val-*` a partir do `[Required]` e do `[StringLength]`. O `_ValidationScriptsPartial.cshtml` carrega o **jQuery Validation** (arquivos em `wwwroot/lib`), que lê esses atributos e mostra o erro **antes** de enviar. É só para responder mais rápido. (Não foi visto funcionando num navegador; veja o aviso no início da seção.)

**No servidor**, sempre, porque a validação do navegador pode ser desligada por quem envia o formulário (comentário no `Criar`):

```csharp
// ChamadosController.cs, POST Criar
if (formulario.SolicitanteId is not null
    && !await _banco.Solicitantes.AnyAsync(s => s.Id == formulario.SolicitanteId))
{
    ModelState.AddModelError(nameof(formulario.SolicitanteId), TextosDaTela.SolicitanteInexistente);
}

if (!ModelState.IsValid)
{
    await PreencherSolicitantes(formulario);
    return View(formulario);
}
```

- **`ModelState`** guarda o resultado do *model binding* (preencher o ViewModel com os campos) e das validações. `ModelState.IsValid` é `false` se algo falhou.
- Diferente da API: aqui **não** tem `[ApiController]`, então o MVC **não** responde 400 sozinho. A action confere `IsValid` e, se falhou, devolve **a mesma view** com os dados digitados e as mensagens (status 200).
- **`ModelState.AddModelError(campo, mensagem)`** acrescenta um erro à mão: com o nome de um campo, aparece no `asp-validation-for` daquele campo; com `string.Empty`, é um erro geral e aparece no `asp-validation-summary`. É assim que as **exceções do domínio** viram mensagem na tela:

```csharp
catch (RegraDeNegocioException ex)
{
    // Chave "" = erro geral do formulário (aparece no resumo de erros).
    ModelState.AddModelError(string.Empty, ex.Message);
    ...
    return View(formulario);
}
```

- **Mensagens em português:** quando o texto enviado nem vira o tipo do campo (ex.: `SolicitanteId=abc`), o ASP.NET Core gera uma mensagem padrão em inglês. O `Program.cs` troca essas mensagens pelas de `TextosDaTela` (`opcoes.ModelBindingMessageProvider.Set...Accessor(...)`). O teste `CriarPost_SolicitanteQueNaoEhNumero_MostraErroEmPortugues` confere: tem "não é válido" e não tem "is not valid".

### Anti-forgery (CSRF)

**CSRF** (Cross-Site Request Forgery) é quando **outro site** faz o navegador do usuário enviar um formulário para o seu sistema sem ele saber, aproveitando que ele já está com o sistema aberto. Exemplo: uma página maliciosa com um formulário escondido que faz POST em `/Chamados/Encerrar/1`.

A proteção, explicada no comentário do `Criar`:

- O `<form asp-action=...>` do Razor coloca sozinho um campo escondido **`__RequestVerificationToken`**, e o navegador guarda um **cookie** que combina com ele.
- `[ValidateAntiForgeryToken]` em cima da action confere os dois. Sem eles, o POST é recusado com **400**. Outro site não consegue ler o token da sua página, então não consegue montar um POST válido.
- No Laravel, é o `@csrf` dentro do formulário.

Todas as actions POST do `ChamadosController` têm `[ValidateAntiForgeryToken]`. O teste `CriarPost_SemToken_Retorna400` prova que um POST sem token é recusado. Os outros testes fazem como o navegador: abrem a página, leem o token do HTML (`LerToken`) e o mandam junto. O filtro da lista é um formulário **GET**, que não muda dados e por isso não precisa do token (comentário no `Index.cshtml`).

### PRG (Post/Redirect/Get) e `TempData`

```csharp
// ChamadosController.cs, POST Criar
_banco.Chamados.Add(chamado);
await _banco.SaveChangesAsync();

TempData[ChaveSucesso] = TextosDaTela.ChamadoCriado;
return RedirectToAction(nameof(Detalhes), new { id = chamado.Id });
```

- **PRG**: depois de um POST que **deu certo**, a action não devolve uma página; ela **redireciona** (resposta **302** com o cabeçalho `Location`) para uma página GET. O navegador então faz o GET. Se o usuário apertar **F5**, o navegador repete só o GET, e **não cria o chamado de novo**.
- Se o POST **falhou na validação**, a action devolve a view direto (sem redirecionar), para manter o que o usuário digitou.
- **`TempData`** guarda um valor **até a próxima requisição**, a do redirecionamento (é o `->with('sucesso', ...)` do Laravel, que usa a sessão "flash"). O `_Layout.cshtml` lê e mostra:

```cshtml
@if (TempData[ChamadosController.ChaveSucesso] is string sucesso)
{
    <p class="mensagem mensagem-sucesso" role="status">@sucesso</p>
}
```

- Nas ações **Encerrar** e **IniciarAtendimento**, o método `AplicarAcao` usa PRG **nos dois casos**: deu certo → `TempData[ChaveSucesso]`; regra quebrada (ex.: já encerrado) → `TempData[ChaveErro]`. Sempre volta para Detalhes.
- `ViewData[ChaveErro]` é usado quando o erro aparece **na mesma requisição**, sem redirecionamento (filtro de situação inválido na lista).
- As chaves `"Sucesso"` e `"Erro"` são constantes no controller (`ChaveSucesso`, `ChaveErro`), usadas pelo controller e pelo layout.

### Overposting: o erro que o revisor encontrou

Este é um ótimo assunto de entrevista, porque é um erro **real** deste projeto, encontrado na revisão e corrigido.

**O que é:** o *model binding* do MVC preenche **qualquer** propriedade do ViewModel que tenha um campo com o mesmo nome no formulário enviado, **mesmo que a tela não mostre esse campo**. Quem monta o POST na mão (com `curl`, pelas ferramentas do navegador etc.) pode mandar campos extras.

**Como aparece no projeto:** na tela de edição, a URL diz qual chamado editar (`/Chamados/Editar/5`). Mas, sem a correção, um POST para `/Chamados/Editar/5` com um campo `Id=2` no corpo acabava alterando o **chamado 2**. O teste de regressão reproduz exatamente esse ataque:

```csharp
// tests/Chamados.Testes/TelasChamadosTestes.cs
var resposta = await Enviar($"/Chamados/Editar/{idDaUrl}", "/Chamados/Criar", new()
{
    ["Id"] = idDoCorpo,                  // campo extra, que a tela não tem
    ["Titulo"] = "Editado pelo corpo",
    ["Prioridade"] = "Baixa"
});
```

(O registro do projeto não guarda o comando exato que o revisor usou; o teste acima é a forma reproduzível do mesmo problema.)

**Por que aconteceu:** um parâmetro simples como `int id` pode vir de vários lugares. O comentário no controller explica: "Sem isso, o MVC procura `id` primeiro nos campos do formulário e depois na rota". Ou seja, o **formulário é lido antes da rota**, e o `Id=2` do corpo ganhava do `5` da URL. Além disso, o ViewModel tinha a propriedade `Id`, que também seria preenchida pelo corpo.

**A correção, em dois lugares:**

```csharp
// ChamadosController.cs
[HttpPost]
[ValidateAntiForgeryToken]
public async Task<IActionResult> Editar([FromRoute] int id, ChamadoFormulario formulario)
```

```csharp
// ChamadoFormulario.cs
[BindNever]
public int Id { get; set; }
```

- **`[FromRoute]`**: o `id` vem **só da URL**. O mesmo foi feito no POST de `Encerrar` (`ConfirmarEncerramento`) e no `IniciarAtendimento`.
- **`[BindNever]`**: o MVC **nunca** lê `ChamadoFormulario.Id` do que o usuário enviou. Quem preenche é o controller (`CompletarParaMostrar`), a partir do chamado do banco.
- No Laravel, a ideia é parecida com o `$fillable` / `$guarded` do Model (comentário no ViewModel).

**Os testes de regressão** (um *teste de regressão* garante que um erro corrigido não volte):

- `EditarPost_ComIdDeOutroChamadoNoCorpo_SoAlteraOChamadoDaUrl`: cria dois chamados, edita o da URL mandando o Id do outro no corpo, e confere que o redirecionamento foi para o chamado da URL, que ele mudou, e que **o outro continua igual**.
- `EncerrarPost_ComIdDeOutroChamadoNoCorpo_SoEncerraOChamadoDaUrl`: o mesmo truque no Encerrar; confere que só o chamado da URL ficou encerrado.

Lição geral: **nunca confie no que vem do formulário para decidir *qual* registro mexer**; o identificador vem da rota, e só os campos que a tela realmente edita devem ser aceitos. A API (etapa 2) não tinha esse problema porque o `EdicaoDeChamadoEntrada` não tem `Id` nem `SolicitanteId`.

### XSS: por que o Razor escapa o HTML

**XSS** (Cross-Site Scripting) é quando um texto digitado por um usuário (ex.: o título de um chamado) contém código, como `<script>...</script>`, e outra pessoa, ao abrir a página, tem esse código **executado** no navegador dela.

O Razor se protege sozinho: **`@chamado.Titulo` escreve o valor escapado**. Os caracteres especiais viram entidades HTML (`<` vira `&lt;`), então um `<script>` digitado aparece **como texto** e não roda. É o mesmo que o `{{ }}` do Blade faz (comentário no `Index.cshtml`). O revisor testou criando um chamado com `<script>` no título e confirmou que ele saiu escapado. Esse teste foi feito à mão; não há teste automático de XSS em `TelasChamadosTestes.cs`.

Um efeito colateral, visível nos testes: o Razor também codifica acentos (`ã` vira `&#xE3;`). Por isso os testes usam `WebUtility.HtmlDecode` antes de procurar textos com acento (`LerHtml`).

O jeito de **desligar** o escape no Razor é `@Html.Raw(...)` (no Blade, `{!! !!}`). O projeto não usa; só use com HTML que você mesmo gerou, nunca com texto do usuário.

### CSS próprio, sem Bootstrap

`src/Chamados.Web/wwwroot/css/site.css` (cerca de 280 linhas) foi escrito à mão, **sem Bootstrap**. O que vale saber explicar:

- **Variáveis CSS** no `:root` (`--cor-principal: #1f5fa8;`, `--cor-perigo`...), usadas com `var(--cor-principal)`: troca a cor num lugar só.
- `box-sizing: border-box` em tudo: a largura passa a incluir borda e espaçamento.
- **Flexbox** no menu e nas ações (`display: flex; flex-wrap: wrap; gap: 1rem;`): em tela estreita, os itens quebram linha.
- A tabela fica dentro de `.tabela-rolagem`, para a rolagem horizontal ser só da tabela em telas estreitas.
- `.oculto`: texto só para leitores de tela (ex.: "Ver **chamado 5**"), escondido da vista. Junto com `role="alert"` e `aria-label`, ajuda na acessibilidade.
- Contorno visível no `:focus`, para quem navega com Tab.
- Classes que o próprio ASP.NET Core gera na validação (`input-validation-error`, `field-validation-error`, `validation-summary-valid`) recebem estilo.
- **Etiquetas por situação/prioridade**: `.situacao-aberto`, `.situacao-emandamento`, `.situacao-encerrado` etc., com o nome da classe vindo do enum na view.
- No layout, `asp-append-version="true"` no `<link>` do CSS acrescenta um código ao endereço; quando o arquivo muda, o navegador baixa a versão nova em vez da do cache.

### O caminho de um clique: encerrar um chamado

Esta é a pergunta mais importante da etapa. Siga com os arquivos abertos.

**1. Na tela de Detalhes, o usuário clica em "Encerrar".**
Em `Views/Chamados/Detalhes.cshtml`, o botão é um link (só aparece se o chamado não está encerrado):

```cshtml
<a class="botao botao-perigo" asp-action="Encerrar" asp-route-id="@Model.Id">Encerrar</a>
```

O tag helper gerou `href="/Chamados/Encerrar/5"`. O navegador faz **GET `/Chamados/Encerrar/5`**.

**2. Rota → controller (GET de confirmação).**
A rota padrão do `Program.cs` (`{controller=Chamados}/{action=Index}/{id?}`) quebra a URL em `Chamados` / `Encerrar` / `5` e chama `ChamadosController.Encerrar(int id)`. O ASP.NET Core cria o controller e **injeta um `AppDbContext` novo** (scoped, etapa 3).

**3. Controller → banco (leitura).**
`BuscarComSolicitante(5)` faz `_banco.Chamados.Include(c => c.Solicitante).FirstOrDefaultAsync(c => c.Id == id)`. O EF Core gera um `SELECT` com `JOIN` em `Solicitantes` (por causa do `Include`) e o SQLite devolve a linha. Se não existir: `NotFound()` (404).

**4. View de confirmação → HTML.**
`return View(new EncerramentoFormulario { Chamado = chamado });` renderiza `Views/Chamados/Encerrar.cshtml` dentro do `_Layout.cshtml`. O ViewModel `EncerramentoFormulario` leva o chamado (só para mostrar) e o campo `Solucao`. A página mostra "Tem certeza que deseja encerrar o chamado...?" e o formulário com a caixa de texto da solução:

```cshtml
<form asp-action="Encerrar" asp-route-id="@chamado.Id" method="post" class="formulario">
    ...
    <label asp-for="Solucao"></label>
    <textarea asp-for="Solucao" rows="5"></textarea>
    <span asp-validation-for="Solucao" class="erro-campo"></span>
    ...
    <button type="submit" class="botao botao-perigo">Sim, encerrar</button>
```

O tag helper gera `action="/Chamados/Encerrar/5"`, `method="post"`, o `<textarea name="Solucao">` com o rótulo "O que foi feito para resolver?" e o campo escondido `__RequestVerificationToken`; a resposta também manda o cookie do anti-forgery. O navegador mostra a página.

**5. O usuário escreve a solução e clica em "Sim, encerrar": POST com token.**
O navegador envia **POST `/Chamados/Encerrar/5`** com os campos `Solucao` e `__RequestVerificationToken` no corpo, e o cookie.

**6. Rota → action POST.**
A rota aponta para a action `Encerrar`; como é POST, entra o método com `[HttpPost]` e `[ActionName(nameof(Encerrar))]`: `ConfirmarEncerramento([FromRoute] int id, EncerramentoFormulario formulario)`. O model binding preenche `formulario.Solucao` com o texto digitado (o `Chamado` do formulário tem `[BindNever]`: vem sempre do banco). Antes de rodar, o `[ValidateAntiForgeryToken]` confere token + cookie (sem eles, 400). O `[FromRoute]` garante que o `id` é o `5` da URL.

**7. Controller → banco → domínio.**
- `BuscarComSolicitante(id)`: `SELECT` com `JOIN` no SQLite (se não existir, 404).
- Se a validação do ViewModel falhou (solução vazia, curta ou longa) e o chamado não está encerrado, volta para a mesma tela com o erro e o texto digitado (`return View(formulario)`).
- Senão, chama **`chamado.Encerrar(formulario.Solucao!)`** (`src/Chamados.Dominio/Chamado.cs`, etapa 1): se já estiver encerrado, lança `RegraDeNegocioException`; se a solução não passar nas regras, também lança; se não, muda `Situacao` para `Encerrado`, grava `DataEncerramento = DateTime.Now` e `Solucao`.

**8. `SaveChangesAsync` → SQL `UPDATE` no SQLite.**
`await _banco.SaveChangesAsync();`: o EF Core percebe que `Situacao`, `DataEncerramento` e `Solucao` mudaram e manda um `UPDATE Chamados SET ... WHERE Id = @p` **com parâmetros** para o arquivo `chamados.db`. (A situação vai como o texto `'Encerrado'`, por causa do `HasConversion<string>()` da etapa 3.)

**9. TempData + Redirect (PRG).**
Deu certo: `TempData[ChaveSucesso] = "Chamado encerrado com sucesso."`. Se deu `RegraDeNegocioException` porque o chamado já estava encerrado: `TempData[ChaveErro] = ex.Message`. Nos dois casos: `RedirectToAction(nameof(Detalhes), new { id })`. (Se a exceção foi da solução, o erro vai para o campo e a mesma tela volta, sem redirecionar.) A resposta é **302** com `Location: /Chamados/Detalhes/5`.

**10. GET Detalhes.**
O navegador segue o redirecionamento: **GET `/Chamados/Detalhes/5`** → rota → `ChamadosController.Detalhes(5)` → um `AppDbContext` **novo** (é outro pedido) → `SELECT` com `JOIN` → `return View(chamado);`.

**11. View → HTML → navegador.**
`Detalhes.cshtml` monta a página dentro do `_Layout.cshtml`:
- o layout lê `TempData["Sucesso"]` e mostra a faixa verde "Chamado encerrado com sucesso." (o TempData é consumido e some na próxima página);
- `_Etiquetas.cshtml` mostra a etiqueta "Encerrado" com a classe `situacao-encerrado`;
- "Encerrado em" mostra a data formatada por `TextosDaTela.Data` (`dd/MM/yyyy HH:mm`);
- "Solução" mostra o texto gravado (ou "Encerrado sem registro de solução (antes desta versão)." se estiver vazio);
- os botões Editar e Encerrar **não aparecem** mais (`@if (!Model.EstaEncerrado)`).

O HTML volta para o navegador, que aplica o `site.css`.

O teste `EncerrarPost_ChamadoAberto_EncerraEDepoisNaoDeixaEncerrarDeNovo` percorre esse caminho: cria um chamado, lê o token da página de encerrar, faz o POST, confere o 302, abre Detalhes e confere a mensagem; depois tenta de novo e confere a mensagem "Este chamado já está encerrado.". O comentário no topo do `ChamadosController.cs` descreve o mesmo caminho para o botão "Salvar" da edição.

Resumo em uma linha: **clique → HTTP → rota → controller → (ViewModel/validação) → domínio → DbContext → SQL → banco → e de volta: entidade → View (Razor) → HTML → navegador.**

### Testes das telas

`tests/Chamados.Testes/TelasChamadosTestes.cs` usa a mesma `FabricaDeTestes` (SQLite temporário) da etapa 3, mas pede **páginas HTML** e confere o texto:

- O cliente é criado com `AllowAutoRedirect = false`, para o teste **ver o 302** do PRG em vez de segui-lo sozinho.
- `LerToken` abre a página do formulário e tira o `__RequestVerificationToken` do HTML com uma expressão regular; `Enviar` manda o formulário (`FormUrlEncodedContent`) com o token, como o navegador.
- Cobrem: página inicial com a lista; filtro por situação (válido e inválido, como `?situacao=2`); 404 em Detalhes, Editar e Encerrar com Id inexistente; editar um encerrado (aviso, sem `<form>`); criar válido (302 + mensagem + Aberto) e sem título (erro na mesma tela); POST sem token (400); editar encerrado pelo POST (mensagem da regra); encerrar e encerrar de novo; os dois testes de overposting; prioridade `"2"`, `"7"` ou `"Urgente"` (erro em português); `SolicitanteId=abc` (erro em português).

### Decisões de implementação (não vieram do enunciado)

- A **ação "Iniciar atendimento"** nas telas (botão em Detalhes). Hoje o botão abre a página `/Chamados/IniciarAtendimento/5`, onde se escolhe o analista; o POST chama o `IniciarAtendimento(analistaId)` acrescentado na etapa 1.
- O **`LeitorDeEnum`** (`src/Chamados.Web/LeitorDeEnum.cs`): regra única para ler prioridade e situação, aceitando o nome sem diferenciar maiúsculas e recusando números.
- O **`NomeDoEnumAttribute`** (`src/Chamados.Web/NomeDoEnumAttribute.cs`): o atributo de validação que usa o `LeitorDeEnum`, nos DTOs da API e no ViewModel.
- Os **textos das telas em `TextosDaTela`** (`src/Chamados.Web/ViewModels/TextosDaTela.cs`): mensagens de sucesso, nomes amigáveis dos enums ("Média", "Em andamento"), formato de data e as mensagens do model binding em português.
- Também: o filtro por situação na lista, a página de confirmação antes de encerrar e a mudança da rota padrão para abrir a lista de chamados em `/`.

### Perguntas de entrevista (etapa 4)

**1. Explique o caminho de um clique, da tela até o banco e de volta.**

> Usando o botão "Sim, encerrar": o navegador envia um POST para `/Chamados/Encerrar/5`, com o token anti-forgery. A rota padrão `{controller}/{action}/{id?}` leva ao `ChamadosController`, na action POST de Encerrar; o `[ValidateAntiForgeryToken]` confere o token e o `[FromRoute]` pega o id da URL. O controller recebe um `AppDbContext` por injeção de dependência, busca o chamado (o EF faz um SELECT no SQLite) e chama `chamado.Encerrar(solucao, analistaId)`, onde está a regra: se já estiver encerrado ou a solução for inválida, lança exceção; se não, muda a situação e grava a data e a solução. Depois, `SaveChangesAsync` faz o UPDATE com parâmetros. O controller guarda a mensagem no TempData e redireciona (PRG, 302) para Detalhes. O navegador faz o GET, o controller lê o chamado de novo do banco e devolve a view Razor, que, dentro do layout, monta o HTML com a mensagem verde e a etiqueta "Encerrado".

**2. O que é overposting e como foi corrigido no projeto?**

> É quando quem envia o formulário manda campos extras que a tela não mostra, e o model binding preenche esses campos mesmo assim. No projeto, um POST para `/Chamados/Editar/5` com `Id=2` no corpo alterava o chamado 2, porque o MVC procura o `id` primeiro no formulário e depois na rota. A correção foi colocar `[FromRoute]` no parâmetro `id` das actions POST, para ele vir só da URL, e `[BindNever]` na propriedade `Id` do ViewModel, para o MVC nunca ler esse campo do formulário. Dois testes de regressão mandam o Id de outro chamado no corpo e conferem que só o chamado da URL mudou. No Laravel, a proteção parecida é o `$fillable`/`$guarded`.

**3. Para que servem o token anti-forgery e o padrão PRG?**

> O token anti-forgery protege contra CSRF: outro site não consegue fazer o navegador do usuário enviar um formulário válido para o sistema, porque o POST precisa de um campo escondido gerado na página e de um cookie que combina com ele; o `[ValidateAntiForgeryToken]` recusa com 400 sem os dois (no Laravel é o `@csrf`). O PRG, Post/Redirect/Get, é redirecionar para uma página GET depois de um POST que deu certo: assim, se o usuário apertar F5, o navegador repete só o GET e não grava de novo. A mensagem de sucesso atravessa o redirecionamento pelo TempData.

---

## Etapa 5: Manutenção

É o dia a dia de quem mantém sistemas internos: chegam chamados sobre o próprio sistema, e você investiga, corrige, testa e responde ao usuário. Foram simulados 3 chamados fictícios, um de cada tipo. Cada arquivo segue a ordem: dados do chamado, descrição do usuário, investigação, causa, solução, teste e resposta ao usuário.

| Arquivo | Tipo | Mudou código? |
|---|---|---|
| `docs/chamados/01-erro-botao-editar-some-em-andamento.md` | Erro (plantado de propósito) | Sim: view `Detalhes.cshtml` + teste de regressão |
| `docs/chamados/02-melhoria-dias-em-aberto.md` | Melhoria | Sim: domínio, telas, CSS e testes |
| `docs/chamados/03-duvida-nao-consigo-editar.md` | Dúvida de usuário | Não: resposta ao usuário e nota interna |

> Quem atende chamados num sistema como o GLPI já vive isto do lado do atendimento. A diferença aqui é que o "equipamento com defeito" é o próprio código.

### Chamado 01: como foi a investigação de um erro

O usuário disse: "o botão Editar sumiu do meu chamado Em andamento". O erro foi **colocado de propósito**, para simular a manutenção. Os passos seguidos servem para qualquer bug:

1. **Reproduzir antes de mexer.** O app subiu num banco temporário (`/tmp/chamados-etapa5.db`, nunca no `chamados.db`), e o `curl` procurou os links dos botões nos chamados 1 (Aberto) e 2 (Em andamento). Resultado: o chamado 2 não tinha botão nenhum, mas `/Chamados/Editar/2` abria normalmente (200). Ou seja, **a regra deixava editar; só a tela escondia**.
2. **Separar regra de tela.** A regra "encerrado não pode ser editado" fica no domínio (`Chamado.Editar`, que confere `EstaEncerrado`). Ela não fala de "Em andamento". Então o problema estava na tela.
3. **Achar a linha.** Em `src/Chamados.Web/Views/Chamados/Detalhes.cshtml`, a condição estava `@if (Model.Situacao == Situacao.Aberto)`. Com três situações, "está aberto?" não é o mesmo que "não está encerrado?": EmAndamento ficava de fora.
4. **Corrigir usando a regra que já existe.** Hoje a linha 24 é `@if (!Model.EstaEncerrado)`. Usar a propriedade do domínio, em vez de repetir a comparação na tela, deixa a regra num lugar só.

### Por que nenhum teste existente pegou o bug

Com o bug no código, a suíte inteira passou (85 de 85, na época). **Nenhum teste olhava os botões da tela de Detalhes.** Os testes das regras estavam certos (a regra estava certa); o erro estava num lugar sem teste.

Lição: **teste verde só prova o que ele confere.** Não prova que o sistema todo está certo.

### Teste de regressão

**Teste de regressão** é um teste escrito para um bug que já aconteceu, para ele não voltar sem ninguém perceber. A ordem certa é: escrever o teste, ver o teste **falhar pelo motivo certo** com o bug, corrigir, ver passar.

```csharp
// tests/Chamados.Testes/TelasChamadosTestes.cs (trecho)
[Theory]
[InlineData(IdAbertoDoSeed)]
[InlineData(IdEmAndamentoDoSeed)]
public async Task Detalhes_ChamadoNaoEncerrado_MostraBotoesEditarEEncerrar(int id)
{
    var html = await LerHtml(await _cliente.GetAsync($"/Chamados/Detalhes/{id}"));

    Assert.Contains($"href=\"/Chamados/Editar/{id}\"", html);
    Assert.Contains($"href=\"/Chamados/Encerrar/{id}\"", html);
}
```

- `[Theory]` + `[InlineData]`: o mesmo teste roda duas vezes, uma com cada id (parecido com um *data provider* do PHPUnit).
- Com o bug, só o caso `id: 2` (Em andamento) falhou, com `Not found: "href="/Chamados/Editar/2""`. Falhou pelo motivo certo.
- Existe também o teste do outro lado, `Detalhes_ChamadoEncerrado_NaoMostraBotoesEditarEEncerrar`: garante que a correção não "abriu demais" e mostrou os botões num chamado encerrado.

### Chamado 02: `Chamado.DiasEmAberto(DateTime hoje)`

Pedido: mostrar "Aberto há X dias" e, nos encerrados, "Resolvido em X dias". A conta é uma regra do chamado, então foi para o domínio:

```csharp
// src/Chamados.Dominio/Chamado.cs (trecho)
public int DiasEmAberto(DateTime hoje)
{
    var fim = DataEncerramento ?? hoje;
    if (fim.Date < DataAbertura.Date)
    {
        throw new ArgumentOutOfRangeException(nameof(hoje), Mensagens.DataFinalAntesDaAbertura);
    }

    return (fim.Date - DataAbertura.Date).Days;
}
```

- `DataEncerramento ?? hoje`: o `??` usa o valor da esquerda se ele não for nulo; se for, usa o da direita. Encerrado conta até o encerramento; aberto conta até hoje.
- `.Date` tira as horas: conta dias do calendário (23h de um dia até 8h do outro = 1 dia).
- Data final antes da abertura é erro de quem chamou, então o método **falha logo** com exceção.
- O texto ("1 dia" no singular, "3 dias" no plural) fica em `TextosDaTela.TempoEmAberto` (`src/Chamados.Web/ViewModels/TextosDaTela.cs`); as views `Index.cshtml` e `Detalhes.cshtml` chamam esse método passando `DateTime.Now`.
- Nada mudou no banco: é uma conta feita na hora com colunas que já existiam, então **não precisou de migration**.

### Por que receber "hoje" como parâmetro facilita testar

Se o método usasse `DateTime.Now` lá dentro, o resultado mudaria a cada dia, e o teste não teria um valor fixo para comparar. Recebendo `hoje` de fora, **o teste escolhe a data**:

```csharp
// tests/Chamados.Testes/ChamadoTestes.cs (trecho)
[Fact]
public void DiasEmAberto_ChamadoAberto_ContaAteHoje()
{
    var chamado = CriarChamadoValido();
    var daquiACincoDias = chamado.DataAbertura.AddDays(5);

    Assert.Equal(5, chamado.DiasEmAberto(daquiACincoDias));
}
```

Os outros testes do domínio cobrem: aberto no mesmo dia (0), encerrado (conta até o encerramento, mesmo olhando 30 dias depois) e a abertura no futuro, que devolve 0 (`DiasEmAberto_HojeAntesDaAbertura_RetornaZeroSemErro`). Em `TextosDaTelaTestes.cs` ficam o singular e o plural. Em `TelasChamadosTestes.cs`, dois testes conferem o texto no HTML.

**Cuidado:** o teste `Index_ChamadoAberto_MostraHaQuantosDiasEstaAberto` calcula o esperado com `DateTime.Today`, porque a tela usa `DateTime.Now`. Ele depende da data do dia: se o relógio da máquina estiver antes de 01/12/2026 (data do seed), ele falha.

### Tema para estudar: `TimeProvider`

A ideia de "receber a data de fora" pode ir um passo além. No .NET atual existe a classe **`TimeProvider`**: em vez de chamar `DateTime.Now`, o código recebe um `TimeProvider` (por injeção de dependência) e pergunta a hora a ele. No app real se usa `TimeProvider.System`; no teste, um relógio falso com a data que o teste quiser. Isso resolveria o teste que depende do dia e as datas de abertura e encerramento, que hoje usam `DateTime.Now` direto. **O projeto não usa `TimeProvider`**; fica como exercício.

Ligado a isso: antes, se o chamado tivesse data de abertura no futuro (por exemplo, relógio errado), `DiasEmAberto` lançava exceção e a lista de chamados inteira dava **erro 500** por causa de um chamado só. Isso foi corrigido na melhoria de analistas, projetos e SLA: hoje o método devolve 0 nesse caso.

### Chamado 03: dúvida que não é erro

"Por que não consigo editar meu chamado?" O chamado estava **encerrado**, e a regra do sistema é que encerrado não pode ser editado. A investigação seguiu a regra de dentro para fora (domínio → controller MVC → views → API, que devolve 409) e concluiu que **não era erro**, então **não houve mudança de código**. A regra já tinha testes (por exemplo, `ChamadoTestes.Editar_ChamadoEncerrado_LancaRegraDeNegocio`).

Os números de linha citados no chamado 03 podem ficar desatualizados se o código mudar; procure pelo nome do método.

### Como escrever a resposta ao usuário

Veja as respostas no fim de cada arquivo de `docs/chamados/`. O padrão delas:

- Cumprimentar pelo nome e, se foi erro, pedir desculpa sem enrolar.
- Dizer **o que aconteceu** em linguagem de usuário ("o botão sumia"), sem falar de `cshtml` nem de `if`.
- Dizer **o que fazer agora** ("abra o chamado de novo"; "aperte F5"; "abra um chamado novo citando o nº 3").
- Quando a resposta é "não dá", explicar o **porquê** (guardar o histórico) e oferecer o caminho certo.
- Detalhes técnicos vão numa **nota interna** separada (como no chamado 03), não na resposta ao usuário.

### Perguntas de entrevista (etapa 5)

**1. Chegou um chamado dizendo que um botão sumiu. Como você investiga?**

> Primeiro reproduzo o problema, de preferência num ambiente de teste e não na base de produção, e anoto o que acontece e o que era esperado. Depois separo regra de tela: vejo se a regra de negócio realmente proíbe a ação ou se é só a tela que esconde. No projeto, a página de edição abria pelo endereço, então a regra deixava; o erro era uma condição na view que só aceitava "Aberto" e deixava "Em andamento" de fora. Antes de corrigir, escrevo um teste que falha por causa do bug; depois corrijo, rodo esse teste e a suíte inteira, e respondo ao usuário.

**2. O que é um teste de regressão e por que escrevê-lo antes da correção?**

> É um teste que reproduz um bug que já aconteceu, para ele não voltar sem ninguém perceber. Escrevo antes da correção para ver o teste falhar pelo motivo certo: assim tenho certeza de que ele realmente pega o bug. Se eu escrevesse depois, ele poderia passar sempre, mesmo sem testar nada. No projeto, o teste falhou só no caso "Em andamento", e passou depois da correção.

**3. Por que o método `DiasEmAberto` recebe a data de hoje como parâmetro?**

> Porque o resultado depende do dia. Se o método chamasse `DateTime.Now` lá dentro, o teste daria um resultado diferente a cada dia e não teria um valor fixo para comparar. Recebendo a data de fora, o teste escolhe a data, por exemplo "abertura mais 5 dias", e espera 5. A tela passa `DateTime.Now`. Uma forma mais completa é usar o `TimeProvider` do .NET, injetado, com um relógio falso nos testes.

---

## Etapa 6: Fechamento

Arquivos desta etapa: `README.md` (raiz) e este guia. Nenhum código mudou.

### .NET Framework x .NET atual

São duas "famílias" do .NET. Vagas que pedem ".NET Framework e .NET Core" geralmente têm sistemas antigos (Framework) e novos (.NET atual) convivendo. O .NET Framework **só roda no Windows**, então neste projeto (feito no Linux) ele é **só teoria**.

| .NET Framework (até 4.8) | .NET atual (antes chamado .NET Core; aqui, .NET 10) |
|---|---|
| Só Windows, normalmente hospedado no IIS | Multiplataforma: Windows, Linux e macOS |
| ASP.NET MVC 5 e Web API 2, separados, sobre `System.Web` | ASP.NET Core: MVC e API no mesmo framework (aqui, `ChamadosController` e `Api/ChamadosApiController` no mesmo projeto) |
| Configuração no `Web.config` (XML) e início no `Global.asax` | Início no `Program.cs` e configuração no `appsettings.json` |
| Injeção de dependência com bibliotecas de terceiros | Injeção de dependência nativa (`builder.Services.AddDbContext...` no `Program.cs`) |
| Entity Framework 6 | Entity Framework Core (o usado aqui) |
| Pacotes listados no `packages.config` | `PackageReference` dentro do `.csproj` |
| Só recebe correções, sem versões novas | Versões novas todo ano; as LTS (como o .NET 10) têm suporte longo |

Na prática, num sistema antigo você vai achar `Web.config` em vez de `appsettings.json` e controllers que herdam de classes de `System.Web.Mvc`, mas as ideias (controller, action, rota, model, view, ORM) são as mesmas que você estudou aqui.

### O que mudaria com SQL Server

Está explicado na Etapa 3 ([O que mudaria com SQL Server](#o-que-mudaria-com-sql-server)) e resumido no README. Em uma frase: troca o pacote (`...Sqlite` → `...SqlServer`), o `UseSqlite` por `UseSqlServer` e a connection string, gera as migrations de novo (os tipos das colunas mudam), e a senha da connection string nunca vai para o Git. **Não foi testado** neste projeto.

### Simulação de entrevista

Tente responder em voz alta antes de ler. Ao lado de cada pergunta está o arquivo para revisar.

**1. O que é uma classe, um objeto e uma propriedade? Dê um exemplo do projeto.** (Etapa 1, `src/Chamados.Dominio/Chamado.cs`)

> Classe é o molde (`Chamado`); objeto é uma instância criada com `new`, um chamado específico; propriedade é um dado do objeto com `get` e `set`, como `Titulo`. No `Chamado`, as propriedades têm `private set`, então só os métodos da classe (`Editar`, `Encerrar`) mudam os dados, e as regras ficam num lugar só.

**2. Como as regras do chamado foram garantidas e testadas?** (Etapa 1, `Chamado.cs` e `tests/Chamados.Testes/ChamadoTestes.cs`)

> As regras estão nos métodos da classe: título e solicitante obrigatórios no construtor, situação inicial Aberto, `Encerrar` grava a data e exige a solução, e editar ou encerrar um chamado encerrado lança `RegraDeNegocioException`. Cada regra tem testes xUnit, com o caminho feliz e o caminho de erro, usando `Assert.Throws` para conferir a exceção.

**3. Qual a diferença entre 200, 201, 204, 400, 404 e 409? Onde aparecem na API?** (Etapa 2, `src/Chamados.Web/Controllers/Api/ChamadosApiController.cs`)

> 200 é sucesso com corpo (GET, PUT); 201 é criado, no POST, com o endereço do novo recurso no cabeçalho `Location`; 204 é sucesso sem corpo, no DELETE; 400 é pedido inválido, como chamado sem título; 404 é id que não existe; 409 é conflito com a regra, como editar ou encerrar um chamado já encerrado, ou excluir um solicitante que tem chamados.

**4. O que é um DTO e o que é injeção de dependência?** (Etapa 2, `Controllers/Api/ModelosDaApi.cs` e `Program.cs`)

> DTO é a classe que define o que a API recebe e devolve, separada da entidade: assim o cliente não manda campos que não deveria (como a situação) e a resposta não expõe tudo. Injeção de dependência é o framework criar e entregar os objetos de que a classe precisa: o controller pede um `AppDbContext` no construtor, e o ASP.NET Core entrega, conforme registrado no `Program.cs`.

**5. O que é uma migration e qual a diferença entre INNER JOIN e LEFT JOIN?** (Etapa 3, `src/Chamados.Web/Migrations/` e `sql/consultas.sql`)

> Migration é um arquivo de código que descreve uma mudança na estrutura do banco, como o histórico de versões das tabelas; o EF Core gera a partir das classes e aplica no banco. INNER JOIN traz só as linhas que têm par nas duas tabelas (chamados com seu solicitante); LEFT JOIN traz todas as linhas da tabela da esquerda, mesmo sem par, com NULL do outro lado (por exemplo, solicitantes sem nenhum chamado, com contagem zero no GROUP BY).

**6. O que é SQL injection e como o projeto se protege?** (Etapa 3, a seção sobre `FromSql` x `FromSqlRaw` neste guia)

> É quando o texto digitado pelo usuário é colado dentro do SQL e muda o comando, por exemplo para apagar dados. A proteção é usar consultas com parâmetros: o valor vai separado do comando e é tratado só como dado. O EF Core já gera SQL com parâmetros, e no SQL escrito à mão o projeto usa `FromSql` com interpolação, que vira parâmetro, e não concatena texto.

**7. Explique o caminho de um clique, da tela até o banco e de volta.** (Etapa 4, `src/Chamados.Web/Controllers/ChamadosController.cs` e `Views/Chamados/`)

> No "Sim, encerrar", o navegador manda um POST para `/Chamados/Encerrar/5` com o token anti-forgery. A rota leva à action do `ChamadosController`, que confere o token, busca o chamado pelo `AppDbContext` (SELECT), chama `chamado.Encerrar(solucao, analistaId)` (a regra) e salva com `SaveChangesAsync` (UPDATE com parâmetros). Depois redireciona (PRG) para Detalhes com a mensagem no TempData; o GET lê o chamado de novo e a view Razor monta o HTML.

**8. Como você atenderia um chamado de erro no sistema?** (Etapa 5, `docs/chamados/01-erro-botao-editar-some-em-andamento.md`)

> Reproduzo num ambiente de teste, separo se o problema é da regra ou da tela, acho a linha, escrevo um teste de regressão e vejo ele falhar, corrijo, rodo a suíte inteira e respondo ao usuário em linguagem simples, dizendo o que aconteceu e o que ele deve fazer. Se não for erro, como no chamado 03, explico a regra e ofereço o caminho certo.

**Pergunta bônus, para responder com honestidade:** "Você tem experiência com C#?"

> Algo como: "Tenho um projeto pessoal de estudo, um sistema de chamados com ASP.NET Core, API, EF Core e MVC. Sei explicar como ele funciona. Experiência profissional com C# ainda não tenho." Só diga que sabe explicar o que você realmente estudou.

---

## Melhoria pós-projeto: solução ao encerrar

**Melhoria feita em 17/12/2026.**

### O pedido

Como no GLPI: não basta o chamado ficar "Encerrado", é preciso registrar **o que foi feito** para resolver. Regra nova: ao encerrar, a **solução é obrigatória**, com no mínimo 10 e no máximo 2000 caracteres (sem contar os espaços das pontas). O mínimo existe para não aceitar respostas vazias como "ok".

### Uma mudança que atravessa todas as camadas

Um campo novo e obrigatório mexe no sistema inteiro. Siga a ordem, de dentro para fora (a tabela mostra o estado desta melhoria; depois, a melhoria seguinte acrescentou o analista, e hoje o método é `Encerrar(string solucao, int analistaId)`):

| Camada | Arquivo | O que mudou |
|---|---|---|
| Domínio | `src/Chamados.Dominio/Chamado.cs` | propriedade `string? Solucao { get; private set; }`; `Encerrar()` virou `Encerrar(string solucao)`, com as regras (veja a Etapa 1) |
| Domínio | `Limites.cs` e `Mensagens.cs` | `TamanhoMinimoDaSolucao = 10`, `TamanhoMaximoDaSolucao = 2000` e as mensagens `SolucaoObrigatoria`, `SolucaoMuitoCurta`, `SolucaoMuitoLonga` |
| Banco | `src/Chamados.Web/Dados/AppDbContext.cs` | `chamado.Property(c => c.Solucao).HasMaxLength(Limites.TamanhoMaximoDaSolucao)`, **sem** `IsRequired()` |
| Banco | `Dados/DadosIniciais.cs` | o chamado 3 do seed (encerrado) ganhou uma solução |
| Banco | `Migrations/20261217135808_AdicionaSolucaoNoChamado.cs` | `AddColumn` da coluna `Solucao` e `UpdateData` do seed |
| API | `Controllers/Api/ModelosDaApi.cs` e `ChamadosApiController.cs` | DTO `EncerramentoEntrada` (corpo `{"solucao": "..."}`); `ChamadoResposta` devolve `solucao`; 400 se a solução for inválida |
| Tela | `ViewModels/EncerramentoFormulario.cs`, `Views/Chamados/Encerrar.cshtml`, `Controllers/ChamadosController.cs` | caixa de texto "O que foi feito para resolver?", validação e erro no campo |
| Tela | `Views/Chamados/Detalhes.cshtml` e `wwwroot/css/site.css` | mostra a solução (ou o aviso de chamado antigo sem solução) |
| SQL | `sql/consultas.sql` (consulta 7) | encerrados com a solução, usando `COALESCE` para o `NULL` |
| Testes | `tests/Chamados.Testes/` | testes do domínio (`Encerrar_SemSolucao_...`, `Encerrar_SolucaoCurtaDemais_...`, `Encerrar_SolucaoLongaDemais_...`), da API (`Encerrar_SemSolucaoOuCurta_Retorna400ENaoEncerra`) e das telas (`EncerrarPost_SolucaoSoComEspacosEmVolta_MostraErroDoDominio`, `Detalhes_SolucaoComScript_SaiEscapada`...) |
| Manual | `src/Chamados.Web/Chamados.http` | pedidos de encerrar sem solução (400), curta (400), válida (200) e de novo (409) |

Repare que os números 10 e 2000 vêm de `Limites`, usados pelo domínio, pelo DTO, pelo ViewModel e pelo `AppDbContext`: uma fonte só.

### Por que a coluna é opcional no banco, mas a regra é obrigatória no domínio

No banco, a coluna `Solucao` aceita `NULL` por dois motivos:
1. Chamado **aberto ou em andamento ainda não tem solução**. Se a coluna fosse `NOT NULL`, não daria para gravar um chamado novo.
2. Chamados **encerrados antes desta versão** não têm solução, e não dá para inventar uma.

A obrigação ("para encerrar, precisa de solução") é uma **regra de negócio**, e regra fica no domínio: `Encerrar(string solucao)`. O banco não sabe dizer "obrigatório só quando encerrado"; o domínio sabe.

### Migration num banco que já tem dados

O `chamados.db` de quem já usava o sistema tem chamados. A migration faz:

```csharp
// Migrations/20261217135808_AdicionaSolucaoNoChamado.cs (resumido)
migrationBuilder.AddColumn<string>(name: "Solucao", table: "Chamados",
    type: "TEXT", maxLength: 2000, nullable: true);

migrationBuilder.UpdateData(table: "Chamados", keyColumn: "Id", keyValue: 3,
    column: "Solucao", value: "Instalei o leitor de PDF gratuito ...");
```

- `AddColumn` com `nullable: true` vira um `ALTER TABLE` que acrescenta a coluna `Solucao` aceitando `NULL` (o SQL exato que o EF gera não foi conferido neste guia; dá para ver com `dotnet ef migrations script`). As linhas que já existem ficam com `NULL`: nada quebra.
- Os chamados encerrados antigos ficam **sem solução**. A tela de Detalhes mostra "Encerrado sem registro de solução (antes desta versão)." (`TextosDaTela.EncerradoSemSolucao`), em itálico (classe `sem-solucao`).
- Os `UpdateData` vêm do **seed** (`HasData`): como o seed mudou, o EF gerou um `UPDATE ... WHERE Id = ...` para cada chamado do seed (Ids 1, 2 e 3). Os chamados 1 e 2 ficam com `NULL`; só o 3, que é encerrado, ganha o texto. Chamados criados por você, com outros Ids, não são tocados.
- Se a coluna fosse `NOT NULL` sem valor padrão, o banco não teria o que colocar nas linhas antigas. Daí a regra geral: num banco com dados, coluna nova entra **opcional** (ou com valor padrão), e a obrigação fica no código.

### `white-space: pre-line` x `Html.Raw` (XSS)

A solução pode ter várias linhas. Em HTML, uma quebra de linha no texto vira espaço. Existem dois jeitos de manter as linhas:

- **Errado:** trocar `\n` por `<br>` e mostrar com `Html.Raw(...)`. O `Html.Raw` desliga o escape do Razor: se alguém digitar `<script>...</script>` na solução, o navegador **executa** o script. Isso é XSS (veja a Etapa 4).
- **O que o projeto faz:** mostra `@Model.Solucao` normal (o Razor escapa, e um `<script>` aparece como texto) e deixa o CSS manter as quebras:

```css
/* wwwroot/css/site.css */
.detalhes .solucao {
  white-space: pre-line;
}
```

`pre-line` mantém as quebras de linha digitadas e junta espaços repetidos. Os testes `Detalhes_SolucaoComScript_SaiEscapada` e `Detalhes_SolucaoComQuebraDeLinha_UsaClasseQueMantemAsLinhas` conferem as duas coisas.

### `[MinLength]` do DTO x `Trim()` do domínio

A solução é validada duas vezes: no DTO/ViewModel (`[Required]`, `[MinLength(10)]`, `[MaxLength(2000)]`) e no domínio. Por que não basta a primeira?

Pense no texto `"   ok        "` (3 espaços, "ok", 8 espaços):
- `[Required]` passa: não é só espaço.
- `[MinLength(10)]` passa: ele conta **todos** os caracteres, inclusive os espaços (13).
- No domínio, `Encerrar` faz `Trim()` primeiro: sobra `"ok"`, com 2 caracteres. Lança `SolucaoMuitoCurta`.

Na API, o controller pega essa exceção e devolve **400** (409 só se o chamado já estiver encerrado). Na tela, o erro aparece no próprio campo (`ModelState.AddModelError(nameof(formulario.Solucao), ex.Message)`). O teste `EncerrarPost_SolucaoSoComEspacosEmVolta_MostraErroDoDominio` cobre esse caso.

A lição: o DTO é a primeira barreira (erro rápido e mensagem amigável), mas o **domínio é a fonte da verdade**. Qualquer caminho que chame `Encerrar` (API, tela, teste) passa pela mesma regra.

### Perguntas de entrevista (melhoria)

**1. Como você adicionaria um campo novo obrigatório num sistema que já tem dados?**

> Eu colocaria a regra de obrigatório no domínio, no método que precisa dela, e criaria a coluna como opcional no banco (ou com um valor padrão), para não quebrar as linhas que já existem. Aqui, a coluna `Solucao` entrou com `NULL` por uma migration (`ALTER TABLE ... ADD COLUMN`), e o `Encerrar(string solucao)` passou a exigir o texto. Depois atualizaria as outras camadas: DTO da API, ViewModel e tela, e decidiria o que mostrar para os registros antigos (aqui, "Encerrado sem registro de solução"). Por fim, testes do caminho feliz e de erro em cada camada.

**2. Por que validar no DTO e de novo no domínio? Não é repetido?**

> São papéis diferentes. A validação do DTO dá um erro rápido e amigável na entrada. A do domínio é a regra de verdade e vale para qualquer caminho que chame o método. E elas não são iguais: o `[MinLength]` conta espaços, o domínio faz `Trim()` antes. Por exemplo, `"   ok        "` passa no DTO, mas o domínio recusa. Os números (10 e 2000) vêm de uma constante só, `Limites`, para as duas validações não ficarem diferentes.

---

## Melhoria pós-projeto: analistas, projetos, SLA e painel

**Melhoria feita em 17/12/2026.**

### O pedido

Saber **quem** está com cada chamado (analista), **a que projeto** ele pertence, **se está no prazo** (SLA) e ter um **painel** com os números para uma reunião semanal.

### Relações novas: N:1 opcional

Muitos chamados podem ter o mesmo analista, e muitos chamados podem ser do mesmo projeto (N:1, o mesmo tipo da relação com Solicitante). A diferença é que aqui a relação é **opcional**: no `Chamado`, `AnalistaId` e `ProjetoId` são `int?`, então a coluna aceita `NULL`.

```csharp
// src/Chamados.Web/Dados/AppDbContext.cs (resumido)
analista.HasMany(a => a.Chamados)
    .WithOne(c => c.Analista)
    .HasForeignKey(c => c.AnalistaId)
    .OnDelete(DeleteBehavior.Restrict); // não deixa apagar analista que tem chamados
```

- Por que opcional? Chamados antigos não têm analista nem projeto, e um chamado novo ainda não tem analista até alguém começar a atender. O projeto também é opcional (nem todo chamado é de um projeto).
- A obrigação fica no domínio, como na solução: `IniciarAtendimento(analistaId)` e `Encerrar(solucao, analistaId)` lançam `AnalistaObrigatorio` se o analista não vier. Na API, o corpo é `{"analistaId": 1}` e `{"solucao": "...", "analistaId": 1}`; analista que não existe dá 400.
- A migration `20261217143334_AdicionaAnalistasProjetosESla` cria as tabelas, as colunas `AnalistaId` e `ProjetoId` (com `NULL` nas linhas que já existiam) e, pelo `HasData`, os 5 analistas e 4 projetos fictícios. Por isso eles aparecem também num banco que já existia.
- Projeto não se exclui: ele é **concluído** (`Ativo = false`, POST `/Projetos/DefinirAtivo/{id}`) e some da lista ao criar chamado, mas continua no histórico e no painel.

### SLA no domínio, com "agora" como parâmetro

`src/Chamados.Dominio/Sla.cs` guarda os prazos num lugar só: Alta 1 dia, Média 3, Baixa 5 (dias corridos). O `Chamado` calcula:

```csharp
// src/Chamados.Dominio/Chamado.cs (resumido)
public DateTime PrazoSla => DataAbertura.AddDays(Sla.DiasDePrazo(Prioridade));

public SituacaoDoSla SituacaoSla(DateTime agora)
{
    if (DataEncerramento is DateTime encerramento)
    {
        return encerramento <= PrazoSla ? SituacaoDoSla.CumpridoNoPrazo : SituacaoDoSla.CumpridoComAtraso;
    }
    if (agora > PrazoSla) return SituacaoDoSla.Atrasado;
    if (PrazoSla - agora < TimeSpan.FromHours(Sla.HorasParaVencerEmBreve)) return SituacaoDoSla.VenceEmBreve;
    return SituacaoDoSla.DentroDoPrazo;
}
```

- `agora` vem **de fora**, pelo mesmo motivo do `DiasEmAberto`: o teste escolhe a data e sabe o resultado esperado. A tela, a API e o painel passam `DateTime.Now`.
- `PrazoSla` só tem `get`: é calculado e **não vira coluna** (o `AppDbContext` deixa isso explícito com `Ignore`).
- Um chamado **Alta já nasce "Vence em breve"**: o prazo inteiro é 24 h, e o aviso aparece quando faltam menos de 24 h. Foi uma decisão documentada, não um erro.

### Dados de exemplo idempotentes (e por que não `HasData`)

`src/Chamados.Web/Dados/DadosDeExemplo.cs` cria 48 chamados fictícios, mas **só** quando se roda `dotnet run --project src/Chamados.Web -- --carregar-exemplos`.

- **Idempotente** quer dizer: rodar uma ou dez vezes dá o mesmo resultado. Antes de inserir, o código procura um solicitante "marca" dos exemplos; se ele já existe, não insere nada.
- **Por que não `HasData`?** O `HasData` grava Ids fixos e datas fixas dentro da migration. Os exemplos precisam de datas **relativas ao dia da carga** (para o painel sempre ter chamados das últimas semanas) e de Ids gerados pelo banco (para não bater com chamados que você já criou). Além disso, seriam dados de demonstração dentro do histórico de migrations, para sempre.
- O construtor do `Chamado` grava `DataAbertura = DateTime.Now`, e a data tem `private set`. Para criar chamados "do passado", o código ajusta o valor que o EF vai salvar: `banco.Entry(chamado).Property(c => c.DataAbertura).CurrentValue = abertura;`. É um recurso só para a carga de exemplo; o resto do sistema continua passando pelas regras.

### O painel: o que é calculado no banco e o que é calculado em memória

`PainelController` (`/Painel?dias=7`, `30` ou `90`) monta o `PainelDeChamados` (ViewModel) em duas partes:

| No banco (o EF traduz o LINQ para SQL) | Em memória (C#) |
|---|---|
| `CountAsync` de abertos, em andamento e abertos no período (`SELECT COUNT(*) ... WHERE`) | atrasados, que vencem em 24 h e encerrados no prazo |
| `GroupBy` por setor do solicitante (`GROUP BY` + `COUNT`) | SLA por prioridade e linhas dos analistas |
| `GroupBy` por projeto, contando abertos e encerrados | lista "Para discutir na reunião", ordenada pelo prazo |

O motivo da divisão: `SituacaoSla(agora)` é um método C#, e o EF **não consegue** traduzi-lo para SQL. Então o painel traz para a memória só o necessário (chamados não encerrados e encerrados no período) e calcula o SLA ali. Com centenas de chamados, isso é rápido; com milhões, valeria gravar o prazo numa coluna e filtrar no banco. As consultas 8 a 11 de `sql/consultas.sql` mostram em SQL puro contas parecidas (por analista, por projeto com `HAVING`, por setor, encerrados nos últimos 7 dias).

### CSS de impressão

O painel foi pensado para ser impresso ou salvo em PDF. No `wwwroot/css/site.css`, um bloco `@media print { ... }` só vale na impressão: esconde o menu, os filtros e o rodapé (classes `.topo` e `.nao-imprimir`) e usa `print-color-adjust: exact` para o navegador não tirar a cor das barras. **A impressão não foi testada num navegador real.**

### Perguntas de entrevista (analistas, projetos, SLA e painel)

**1. Por que o cálculo do SLA recebe a data atual como parâmetro, em vez de usar `DateTime.Now` lá dentro?**

> Porque o resultado depende do momento. Se o método lesse o relógio, o teste mudaria de resultado conforme o dia e a hora, e não daria para testar "atrasado" ou "vence em breve" com um valor fixo. Recebendo `agora`, o teste escolhe, por exemplo, "abertura mais 2 dias" para um chamado Alta e espera "Atrasado". No app, a tela passa `DateTime.Now`. Um passo além seria injetar um `TimeProvider`.

**2. No painel, por que algumas contas são feitas no banco e outras em memória?**

> Contagens e agrupamentos simples, como `Count` e `GroupBy` por setor, o EF traduz para `SELECT COUNT(*)` e `GROUP BY`, e só os números voltam: é o mais eficiente. Já a situação do SLA é um método C# no domínio, que o EF não sabe transformar em SQL; por isso o painel traz só os chamados necessários e calcula em memória. Como a base é pequena, isso é aceitável; numa base grande, eu gravaria o prazo numa coluna para filtrar no próprio banco.
