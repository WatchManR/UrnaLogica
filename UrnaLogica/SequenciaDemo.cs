namespace UrnaLogica;

internal sealed record PassoDemo(RegistroTecnico? Registro = null, Local? Destino = null);

// Descreve a reprodução. As regras de movimento continuam em MapaDasSecoes.
internal sealed class SequenciaDemo
{
    private readonly List<PassoDemo> passos = [];
    private int proximo;
    public ResultadoBusca Resultado { get; }
    public bool Terminou => proximo >= passos.Count;
    public int Executados => proximo;
    public int Total => passos.Count;

    public SequenciaDemo(Estado inicial, bool incluirExploracao, EstrategiaBusca estrategia = EstrategiaBusca.BFS)
    {
        var registros = new List<RegistroTecnico>();
        Action<RegistroTecnico>? registrar = incluirExploracao ? registros.Add : null;
        Resultado = estrategia == EstrategiaBusca.BFS
            ? BuscaEmLargura.Resolver(inicial, registrar)
            : BuscaEmProfundidade.Resolver(inicial, registrar);
        foreach (RegistroTecnico registro in registros)
            passos.Add(new(Registro: registro));
        if (Resultado.Rota is { } rota)
            foreach (Local destino in rota)
                passos.Add(new(Destino: destino));
    }

    public PassoDemo? Avancar()
    {
        if (Terminou)
            return null;
        return passos[proximo++];
    }
}
