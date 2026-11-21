namespace UrnaLogica;

internal sealed class Grafo
{
    private readonly Dictionary<Local, IReadOnlyList<Local>> adjacencias;
    public IEnumerable<Local> Vertices => adjacencias.Keys;
    public Grafo(IReadOnlyDictionary<Local, Local[]> dados)
    {
        adjacencias = new();
        foreach ((Local vertice, Local[] vizinhos) in dados)
        {
            if (vizinhos.Any(v => !dados.ContainsKey(v)))
                throw new ArgumentException("Toda conexão deve apontar para um vértice declarado.");
            adjacencias.Add(vertice, Array.AsReadOnly(vizinhos.Distinct().ToArray()));
        }
    }
    public IReadOnlyList<Local> Vizinhos(Local local) =>
        adjacencias.TryGetValue(local, out IReadOnlyList<Local>? vizinhos) ? vizinhos : [];
}
