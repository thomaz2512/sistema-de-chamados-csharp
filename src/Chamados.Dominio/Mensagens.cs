namespace Chamados.Dominio;

// Todas as mensagens de erro das regras ficam num só lugar.
// Assim fica fácil revisar o texto ou traduzir depois.
// "const" é um valor fixo, que nunca muda enquanto o programa roda.
public static class Mensagens
{
    public const string TituloObrigatorio = "O título do chamado é obrigatório.";
    public const string SolicitanteObrigatorio = "O solicitante do chamado é obrigatório.";
    public const string NomeDoSolicitanteObrigatorio = "O nome do solicitante é obrigatório.";
    public const string ChamadoEncerradoNaoPodeSerEditado = "Este chamado está encerrado e não pode ser editado.";
    public const string ChamadoJaEncerrado = "Este chamado já está encerrado.";
    public const string ChamadoJaEmAndamento = "Este chamado já está em andamento.";

    // Analistas e projetos.
    public const string AnalistaObrigatorio = "Escolha o analista responsável.";
    public const string NomeDoAnalistaObrigatorio = "O nome do analista é obrigatório.";
    public const string NomeDoProjetoObrigatorio = "O nome do projeto é obrigatório.";
    public const string ProjetoInvalido = "O projeto informado não é válido.";

    // Mensagens da solução (texto obrigatório ao encerrar).
    // Os números 10 e 2000 estão escritos à mão porque a mensagem precisa ser "const":
    // só constantes podem ir dentro de atributos como [MinLength(..., ErrorMessage = ...)],
    // e uma const não pode montar texto com Limites.TamanhoMinimoDaSolucao.ToString().
    // O teste MensagensDaSolucao_UsamOsMesmosNumerosDeLimites avisa se Limites mudar.
    public const string SolucaoObrigatoria = "Descreva o que foi feito para resolver o chamado.";
    public const string SolucaoMuitoCurta = "A solução precisa ter pelo menos 10 caracteres.";
    public const string SolucaoMuitoLonga = "A solução pode ter no máximo 2000 caracteres.";
}
