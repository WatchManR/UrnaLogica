namespace UrnaLogica;

internal enum Local
{
    Central = 1, ArquivoNorte, UnidadeLeste, PostoDeValidacao, Cofre,
    ArquivoSul, UnidadeOeste, CentroDeValidacao
}
internal enum CenarioMapa { Prototipo, Ampliado }

internal sealed record Estado(Local Posicao, bool TemPista, bool PassagemLiberada, int Energia,
    bool TemSequencia = false, bool PortaOesteLiberada = false, CenarioMapa Cenario = CenarioMapa.Prototipo)
    : IComparable<Estado>
{
    public int CompareTo(Estado? outro) => outro is null ? 1 :
        (Cenario, Posicao, TemPista, PassagemLiberada, TemSequencia, PortaOesteLiberada, Energia)
        .CompareTo((outro.Cenario, outro.Posicao, outro.TemPista, outro.PassagemLiberada,
            outro.TemSequencia, outro.PortaOesteLiberada, outro.Energia));
    public override string ToString() =>
        $"{Posicao}|A{(TemPista ? 1 : 0)}|P{(PassagemLiberada ? 1 : 0)}|S{(TemSequencia ? 1 : 0)}|O{(PortaOesteLiberada ? 1 : 0)}|E{Energia}|{Cenario}";
}
internal sealed record Jogada(bool Valida, Estado Estado, string Mensagem);

internal static class MapaDasSecoes
{
    private static readonly Dictionary<Local, Local[]> Prototipo = new()
    {
        [Local.Central] = [Local.ArquivoNorte],
        [Local.ArquivoNorte] = [Local.Central, Local.UnidadeLeste, Local.PostoDeValidacao],
        [Local.UnidadeLeste] = [Local.ArquivoNorte],
        [Local.PostoDeValidacao] = [Local.ArquivoNorte, Local.Cofre],
        [Local.Cofre] = [Local.PostoDeValidacao]
    };
    private static readonly Dictionary<Local, Local[]> Ampliado = new()
    {
        [Local.Central] = [Local.ArquivoNorte, Local.ArquivoSul],
        [Local.ArquivoNorte] = [Local.Central, Local.UnidadeLeste, Local.ArquivoSul, Local.PostoDeValidacao],
        [Local.UnidadeLeste] = [Local.ArquivoNorte, Local.ArquivoSul],
        [Local.ArquivoSul] = [Local.Central, Local.ArquivoNorte, Local.UnidadeLeste, Local.UnidadeOeste],
        [Local.PostoDeValidacao] = [Local.ArquivoNorte, Local.UnidadeOeste, Local.CentroDeValidacao],
        [Local.UnidadeOeste] = [Local.ArquivoSul, Local.PostoDeValidacao, Local.CentroDeValidacao],
        [Local.CentroDeValidacao] = [Local.PostoDeValidacao, Local.UnidadeOeste, Local.Cofre],
        [Local.Cofre] = [Local.CentroDeValidacao]
    };
    private static readonly Grafo Pequeno = new(Prototipo);
    private static readonly Grafo Completo = new(Ampliado);
    private static Grafo Mapa(CenarioMapa cenario) =>
        cenario == CenarioMapa.Ampliado ? Completo : Pequeno;

    public static Estado Iniciar(int energia = 5, Action<RegistroTecnico>? registrar = null,
        CenarioMapa cenario = CenarioMapa.Prototipo)
    {
        if (!Enum.IsDefined(cenario)) throw new ArgumentOutOfRangeException(nameof(cenario));
        if (energia < 0 || energia > 50) throw new ArgumentOutOfRangeException(nameof(energia));
        var estado = new Estado(Local.Central, false, false, energia, Cenario: cenario);
        registrar?.Invoke(new(nameof(MapaDasSecoes), nameof(Iniciar), "Inicialização de estado", estado.ToString()));
        return estado;
    }

    public static bool Concluido(Estado estado) => estado.Posicao == Local.Cofre &&
        estado.TemPista && (estado.Cenario == CenarioMapa.Prototipo || estado.TemSequencia);

    public static Jogada Mover(Estado estado, Local destino, Action<RegistroTecnico>? registrar = null)
    {
        Jogada Recusar(string motivo)
        {
            registrar?.Invoke(new(nameof(MapaDasSecoes), nameof(Mover), "Validação de transição no grafo",
                motivo + " Estado preservado."));
            return new(false, estado, motivo);
        }
        if (Concluido(estado)) return Recusar("O desafio já foi concluído.");
        if (!Vizinhos(estado.Posicao, estado.Cenario).Contains(destino))
            return Recusar("Não há conexão direta para esse local.");
        if (estado.Energia <= 0) return Recusar("Energia insuficiente. Reinicie o desafio.");
        if (PassagemAutenticacao(estado.Posicao, destino) && !estado.PassagemLiberada)
            return Recusar("Passagem bloqueada. Procure a pista de autenticação na Unidade Leste.");
        if (estado.Cenario == CenarioMapa.Ampliado && destino == Local.UnidadeOeste && !estado.PortaOesteLiberada)
            return Recusar("Unidade Oeste bloqueada. Colete a pista de sequência no Arquivo Sul.");
        if (estado.Cenario == CenarioMapa.Ampliado &&
            destino is Local.CentroDeValidacao or Local.Cofre && (!estado.TemPista || !estado.TemSequencia))
            return Recusar("A validação exige as pistas de autenticação e sequência.");

        bool autenticacao = estado.TemPista || destino == Local.UnidadeLeste;
        bool sequencia = estado.TemSequencia ||
            (estado.Cenario == CenarioMapa.Ampliado && destino == Local.ArquivoSul);
        Estado proximo = estado with
        {
            Posicao = destino, Energia = estado.Energia - 1,
            TemPista = autenticacao, PassagemLiberada = autenticacao,
            TemSequencia = sequencia, PortaOesteLiberada = sequencia
        };
        string mensagem = autenticacao && !estado.TemPista ? "Pista de autenticação coletada." :
            sequencia && !estado.TemSequencia ? "Pista de sequência coletada." : "Movimento realizado.";
        registrar?.Invoke(new(nameof(MapaDasSecoes), nameof(Mover),
            "Grafo por lista de adjacência e transição de estado",
            $"{Nome(estado.Posicao)} → {Nome(destino)}. {proximo}"));
        return new(true, proximo, mensagem);
    }

    public static bool PassagemAutenticacao(Local a, Local b) =>
        (a == Local.ArquivoNorte && b == Local.PostoDeValidacao) ||
        (b == Local.ArquivoNorte && a == Local.PostoDeValidacao);

    public static string Nome(Local local) => local switch
    {
        Local.ArquivoNorte => "Arquivo Norte", Local.UnidadeLeste => "Unidade Leste",
        Local.PostoDeValidacao => "Posto de Validação", Local.ArquivoSul => "Arquivo Sul",
        Local.UnidadeOeste => "Unidade Oeste", Local.CentroDeValidacao => "Centro de Validação",
        _ => local.ToString()
    };
    public static IEnumerable<Local> Locais(CenarioMapa cenario) => Mapa(cenario).Vertices;
    public static IEnumerable<Local> Vizinhos(Local local, CenarioMapa cenario = CenarioMapa.Prototipo) =>
        Mapa(cenario).Vizinhos(local);
}
