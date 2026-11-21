namespace UrnaLogica;

// As regras produzem eventos. A interface escolhe como apresentá-los.
internal sealed record RegistroTecnico(
    string Classe, string Metodo, string Tecnica, string Resultado,
    Estado? EstadoAtual = null, IReadOnlyList<string>? ItensFila = null,
    RetratoAvl? ArvoreAntes = null, RetratoAvl? ArvoreDepois = null)
{
    public override string ToString() =>
        $"[TÉCNICA] {Classe}.{Metodo} | {Tecnica} | {Resultado}";

    public static string Descrever<T>(T valor) => valor is Estado estado
        ? $"{MapaDasSecoes.Nome(estado.Posicao)}, pista={estado.TemPista}, porta={estado.PassagemLiberada}, energia={estado.Energia}, sequência={estado.TemSequencia}"
        : valor?.ToString() ?? "nulo";
}
