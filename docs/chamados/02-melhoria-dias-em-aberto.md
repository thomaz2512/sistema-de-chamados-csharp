# Chamado #2026-0418: mostrar há quantos dias o chamado está aberto

> Chamado fictício (número, pessoa e setor inventados), para simular manutenção.

| Campo | Valor |
|---|---|
| Número | #2026-0418 (fictício) |
| Tipo | Requisição (melhoria) |
| Solicitante | Patrícia Nunes (inventada) |
| Setor | Coordenação de TI |
| Aberto em | 16/12/2026 11:05 |
| Prioridade | Baixa |
| Categoria | Sistemas internos > Sistema de Chamados |

## Descrição do usuário

> "Na reunião de segunda eu preciso saber quais chamados estão parados há muito tempo. Hoje eu
> tenho que olhar a data de abertura de cada um e fazer a conta de cabeça. Dá para a lista mostrar
> 'aberto há X dias'? E nos encerrados, quantos dias levou para resolver?"

## Investigação

1. Olhei onde as datas aparecem: `Views/Chamados/Index.cshtml` (coluna "Abertura") e
   `Views/Chamados/Detalhes.cshtml` ("Aberto em" e "Encerrado em"). Nenhuma das duas faz conta de dias.
2. Onde colocar a conta? A regra "aberto conta até hoje; encerrado conta até o encerramento" é uma
   regra do chamado, então vai para o domínio (`src/Chamados.Dominio/Chamado.cs`), e não para a view.
3. O cuidado principal: a conta depende do dia de hoje. Se o método usasse `DateTime.Now` lá dentro,
   o teste daria um resultado diferente a cada dia. Por isso **"hoje" entra como parâmetro**: o teste
   escolhe a data, e a tela passa `DateTime.Now`.
4. Banco: nada muda. É uma conta feita na hora a partir de colunas que já existem
   (`DataAbertura` e `DataEncerramento`), então **não precisou de migration**.

## Solução

- **Domínio** (`Chamado.cs`): método novo `DiasEmAberto(DateTime hoje)`.
  Conta dias do calendário (usa `.Date`, então 23h de um dia até 8h do outro conta 1 dia).
  Se `hoje` for antes da abertura, lança `ArgumentOutOfRangeException` (erro de quem chamou, falha logo).
  A mensagem ficou em `Mensagens.DataFinalAntesDaAbertura`.
- **Texto da tela** (`ViewModels/TextosDaTela.cs`): `TempoEmAberto(...)` monta
  "Aberto há 3 dias", "Aberto há 1 dia" (singular) ou "Resolvido em 0 dias".
- **Telas**: coluna nova "Tempo" na lista (`Index.cshtml`) e item "Tempo" nos detalhes (`Detalhes.cshtml`).
- **CSS** (`wwwroot/css/site.css`): classe `.tempo` com `white-space: nowrap`, para o texto não
  quebrar no meio da célula.

Trecho principal:
```csharp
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

## Testes

Escritos antes do código. Primeiro rodei e eles nem compilavam (falha esperada):
```
ChamadoTestes.cs(191,33): error CS1061: ‘Chamado’ não contém uma definição para "DiasEmAberto" ...
```

- `tests/Chamados.Testes/ChamadoTestes.cs` (unidade, domínio):
  - `DiasEmAberto_ChamadoAberto_ContaAteHoje` (5 dias depois da abertura → 5)
  - `DiasEmAberto_AbertoNoMesmoDia_RetornaZero`
  - `DiasEmAberto_ChamadoEncerrado_ContaAteOEncerramentoENaoAteHoje` (olhando 30 dias depois, continua 0)
  - `DiasEmAberto_HojeAntesDaAbertura_LancaErro` (caminho de erro)
- `tests/Chamados.Testes/TextosDaTelaTestes.cs` (unidade, texto): singular e plural, aberto e encerrado.
- `tests/Chamados.Testes/TelasChamadosTestes.cs` (tela, pelo HTTP de verdade):
  - `Detalhes_ChamadoEncerrado_MostraEmQuantosDiasFoiResolvido` (chamado 3 do seed, aberto e
    encerrado em 03/12/2026 → "Resolvido em 0 dias")
  - `Index_ChamadoAberto_MostraHaQuantosDiasEstaAberto` (chamado 1 do seed, aberto em 01/12/2026;
    o número esperado é calculado com a data do dia em que o teste roda)

Saída real dos testes de domínio depois da implementação:
```
Aprovado!  – Com falha:     0, Aprovado:     4, Ignorado:     0, Total:     4, Duração: 33 ms - Chamados.Testes.dll (net10.0)
```

## Verificação nas telas (app rodando de verdade)

App num banco temporário (`/tmp/chamados-etapa5.db`), em 16/12/2026. Saída real do curl
(com o HTML decodificado):
```
--- Lista:
                    <th scope="col">Tempo</th>
                        <td class="tempo">Resolvido em 0 dias</td>
                        <td class="tempo">Aberto há 14 dias</td>
                        <td class="tempo">Aberto há 15 dias</td>
--- Detalhes 1:
    <dd class="tempo">Aberto há 15 dias</dd>
        <a class="botao" href="/Chamados/Editar/1">Editar</a>
        <a class="botao botao-perigo" href="/Chamados/Encerrar/1">Encerrar</a>
--- Detalhes 2:
    <dd class="tempo">Aberto há 14 dias</dd>
        <a class="botao" href="/Chamados/Editar/2">Editar</a>
        <a class="botao botao-perigo" href="/Chamados/Encerrar/2">Encerrar</a>
--- Detalhes 3:
    <dd class="tempo">Resolvido em 0 dias</dd>
```
Conta conferida à mão: 01/12 → 16/12 = 15 dias; 02/12 → 16/12 = 14 dias. O app foi parado pelo PID
e o banco temporário apagado. **Não testado:** a aparência num navegador de verdade (só o HTML e o CSS
servido foram conferidos com curl).

## Limitação conhecida

A conta usa dias corridos (inclui fim de semana e feriado). Se a coordenação quiser dias úteis,
é outro chamado: precisaria de uma lista de feriados.

## Resposta ao usuário

> Olá, Patrícia!
>
> A melhoria já está no sistema. Na lista de chamados agora tem uma coluna "Tempo":
> - nos chamados que ainda não foram encerrados aparece, por exemplo, "Aberto há 15 dias";
> - nos encerrados aparece quanto tempo levou, por exemplo, "Resolvido em 2 dias".
>
> A mesma informação aparece quando você abre um chamado. A conta é em dias corridos, contando
> fins de semana e feriados. Se precisar de dias úteis, é só abrir um novo pedido.
>
> Equipe de Suporte de TI
