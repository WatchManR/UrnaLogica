namespace UrnaLogica;

internal sealed record EvidenciaAuditoria(string Item, bool Valida, string Detalhe);
internal sealed record RelatorioAuditoria(bool Consistente, IReadOnlyList<EvidenciaAuditoria> Evidencias,
    ResultadoBusca Solver);
internal sealed record MedicaoBusca(string Cenario, string Algoritmo, int Movimentos,
    int Visitados, int Descobertos, int Pico, int AlturaAvl, int Rotacoes, double MediaMs);
internal sealed record MedicaoOrdenacao(int Tamanho, string Algoritmo,
    long Comparacoes, long Movimentacoes, double MediaMs, int Seed);

internal sealed class SessaoAuditoria
{
    private readonly Action<RegistroTecnico>? registrar;
    private Registro[] origem = [];
    private Registro[] atuais = [];
    private readonly List<Local> movimentos = [];
    public CentralTriagem Triagem { get; }
    public int Seed { get; private set; }
    public IReadOnlyList<Registro> Registros => Array.AsReadOnly(atuais);
    public Estado InicioMapa { get; private set; } = MapaDasSecoes.Iniciar();
    public Estado EstadoMapa { get; private set; } = MapaDasSecoes.Iniciar();
    public bool ArquivoValido { get; private set; }
    public bool CofreValidado { get; private set; }
    public bool MapaConcluido => MapaDasSecoes.Concluido(EstadoMapa);
    public ResultadoOrdenacao<Registro>? UltimaOrdenacao { get; private set; }

    public SessaoAuditoria(Action<RegistroTecnico>? registrar = null)
    {
        this.registrar = registrar;
        Triagem = new(registrar);
        GerarArquivo(30, 2042);
        ReiniciarMapa(CenarioMapa.Ampliado);
    }

    public void GerarArquivo(int tamanho, int seed)
    {
        if (tamanho < 6 || tamanho > 2000) throw new ArgumentOutOfRangeException(nameof(tamanho));
        Seed = seed;
        origem = DadosRegistros.Gerar(tamanho, seed);
        DadosRegistros.ValidarIds(origem);
        atuais = origem.ToArray();
        ArquivoValido = false;
        UltimaOrdenacao = null;
        Triagem.Reiniciar();
        registrar?.Invoke(new(nameof(SessaoAuditoria), nameof(GerarArquivo),
            "Vetor de registros e Fisher-Yates", $"Registros={tamanho}, seed={seed}. Triagem reiniciada."));
    }

    public ResultadoOrdenacao<Registro> OrdenarArquivo(AlgoritmoOrdenacao algoritmo, CriterioRegistro criterio)
    {
        UltimaOrdenacao = Ordenador.Ordenar(atuais, algoritmo, (a, b) => DadosRegistros.Comparar(a, b, criterio), registrar);
        atuais = UltimaOrdenacao.Itens.ToArray();
        Triagem.Reiniciar();
        bool preservou = origem.Length == atuais.Length &&
            origem.ToHashSet().SetEquals(atuais) && atuais.Select(r => r.Id).Distinct().Count() == atuais.Length;
        ArquivoValido = preservou && DadosRegistros.EstaOrdenado(atuais, CriterioRegistro.ZonaSecaoHorario);
        registrar?.Invoke(new(nameof(SessaoAuditoria), nameof(OrdenarArquivo), "Validação do lote",
            ArquivoValido ? "Lote preservado e em ordem zona/seção/horário." : "O lote ainda não atende à ordem zona/seção/horário."));
        return UltimaOrdenacao;
    }

    public void ReiniciarMapa(CenarioMapa cenario)
    {
        InicioMapa = MapaDasSecoes.Iniciar(cenario == CenarioMapa.Prototipo ? 5 : 12, registrar, cenario);
        EstadoMapa = InicioMapa;
        movimentos.Clear();
    }

    public Jogada Mover(Local destino)
    {
        Jogada jogada = MapaDasSecoes.Mover(EstadoMapa, destino, registrar);
        if (jogada.Valida)
        {
            EstadoMapa = jogada.Estado;
            movimentos.Add(destino);
        }
        return jogada;
    }

    public RespostaAcao ResolverEnigmaCofre(bool declarouEquivalentes)
    {
        var semPista = new Estado(Local.ArquivoNorte, false, false, 3);
        var comPista = semPista with { TemPista = true, PassagemLiberada = true };
        bool equivalentes = semPista.CompareTo(comPista) == 0;
        if (declarouEquivalentes != equivalentes)
        {
            CofreValidado = false;
            return new(false, "As pistas e as portas permitem ações diferentes. Revise as duas configurações.");
        }
        var avl = new ArvoreAvl<int, string>(registrar);
        foreach (int chave in new[] { 30, 20, 10 }) avl.Inserir(chave, $"Evidência {chave}");
        bool existente = avl.Buscar(20, out _);
        bool ausente = avl.Buscar(99, out _);
        CofreValidado = existente && !ausente && !equivalentes;
        registrar?.Invoke(new(nameof(SessaoAuditoria), nameof(ResolverEnigmaCofre),
            "Chave canônica e balanceamento AVL", "Estados distintos. Busca 20: encontrada. Busca 99: ausente."));
        return new(CofreValidado, "Cofre validado. A sequência 30, 20, 10 provocou uma rotação à direita.");
    }

    public void ReiniciarCofre() => CofreValidado = false;

    public RelatorioAuditoria Auditar()
    {
        Estado reproduzido = InicioMapa;
        bool caminhoValido = true;
        foreach (Local destino in movimentos)
        {
            Jogada jogada = MapaDasSecoes.Mover(reproduzido, destino);
            if (!jogada.Valida) { caminhoValido = false; break; }
            reproduzido = jogada.Estado;
        }
        caminhoValido &= reproduzido == EstadoMapa && MapaConcluido;
        ResultadoBusca solver = BuscaEmLargura.Resolver(InicioMapa);
        bool solverValido = solver.Rota is not null;
        Estado estadoSolver = InicioMapa;
        if (solver.Rota is { } rota)
            foreach (Local destino in rota)
            {
                Jogada jogada = MapaDasSecoes.Mover(estadoSolver, destino);
                solverValido &= jogada.Valida;
                estadoSolver = jogada.Estado;
            }
        solverValido &= MapaDasSecoes.Concluido(estadoSolver);

        EvidenciaAuditoria[] verificacoes =
        [
            new("Arquivo", ArquivoValido, $"Lote com {atuais.Length} registros. Seed {Seed}. Ordem exigida: zona/seção/horário."),
            new("Custódia", Triagem.Concluida, $"Trilha {string.Join(" → ", Triagem.Fotografar().Trilha)}. E1 a E6 referenciam os seis primeiros IDs do lote validado."),
            new("Mapa", caminhoValido, $"Histórico reexecutado: {movimentos.Count} movimentos. Energia restante: {EstadoMapa.Energia}."),
            new("Cofre", CofreValidado, "Chaves distintas e exercício de rotação, busca existente e ausente."),
            new("Solver", solverValido,
                $"BFS: {string.Join(" → ", (solver.Rota ?? []).Select(MapaDasSecoes.Nome))}. " +
                $"Custo={solver.Rota?.Count}, visitados={solver.OrdemDeVisita.Count}, tempo={solver.Tempo.TotalMilliseconds:F3} ms.")
        ];
        // Segunda aplicação obrigatória de ordenação, na saída da auditoria.
        var ordenadas = Ordenador.Ordenar(verificacoes, AlgoritmoOrdenacao.MergeSort,
            (a, b) => StringComparer.Ordinal.Compare(a.Item, b.Item), registrar).Itens;
        bool consistente = ordenadas.All(e => e.Valida);
        registrar?.Invoke(new(nameof(SessaoAuditoria), nameof(Auditar), "Auditoria integrada",
            consistente ? "Trilha consistente. Cinco selos concluídos." : "Há etapas pendentes na auditoria."));
        return new(consistente, ordenadas, solver);
    }
}

internal static class Experimentos
{
    public const int Repeticoes = 3;
    public static IReadOnlyList<MedicaoBusca> CompararBuscas()
    {
        var medicoes = new List<MedicaoBusca>();
        // Aquecimento fora das medições.
        BuscaEmLargura.Resolver(MapaDasSecoes.Iniciar());
        BuscaEmProfundidade.Resolver(MapaDasSecoes.Iniciar());
        foreach (CenarioMapa cenario in Enum.GetValues<CenarioMapa>())
        {
            Estado inicio = MapaDasSecoes.Iniciar(cenario == CenarioMapa.Prototipo ? 5 : 12, cenario: cenario);
            foreach (EstrategiaBusca estrategia in Enum.GetValues<EstrategiaBusca>())
            {
                ResultadoBusca? resultado = null;
                double tempo = 0;
                for (int i = 0; i < Repeticoes; i++)
                {
                    resultado = estrategia == EstrategiaBusca.BFS
                        ? BuscaEmLargura.Resolver(inicio) : BuscaEmProfundidade.Resolver(inicio);
                    tempo += resultado.Tempo.TotalMilliseconds;
                }
                medicoes.Add(new(cenario.ToString(), estrategia.ToString(), resultado!.Rota?.Count ?? -1,
                    resultado.OrdemDeVisita.Count, resultado.EstadosDescobertos, resultado.PicoDaFila,
                    resultado.AlturaAvl, resultado.RotacoesAvl, tempo / Repeticoes));
            }
        }
        return medicoes;
    }

    public static IReadOnlyList<MedicaoOrdenacao> CompararOrdenacoes(int seed = 2042)
    {
        var medicoes = new List<MedicaoOrdenacao>();
        foreach (AlgoritmoOrdenacao algoritmo in Enum.GetValues<AlgoritmoOrdenacao>())
            Ordenador.Ordenar(DadosRegistros.Gerar(10, seed), algoritmo,
                (a, b) => DadosRegistros.Comparar(a, b, CriterioRegistro.ZonaSecaoHorario));
        foreach (int tamanho in new[] { 20, 100, 500 })
        {
            Registro[] dados = DadosRegistros.Gerar(tamanho, seed);
            foreach (AlgoritmoOrdenacao algoritmo in Enum.GetValues<AlgoritmoOrdenacao>())
            {
                ResultadoOrdenacao<Registro>? resultado = null;
                double tempo = 0;
                for (int i = 0; i < Repeticoes; i++)
                {
                    resultado = Ordenador.Ordenar(dados, algoritmo,
                        (a, b) => DadosRegistros.Comparar(a, b, CriterioRegistro.ZonaSecaoHorario));
                    tempo += resultado.Tempo.TotalMilliseconds;
                }
                medicoes.Add(new(tamanho, algoritmo.ToString(), resultado!.Comparacoes,
                    resultado.Movimentacoes, tempo / Repeticoes, seed));
            }
        }
        return medicoes;
    }

    public static string Configuracao =>
#if DEBUG
        "Debug";
#else
        "Release";
#endif

    public static string Ambiente => $"{System.Runtime.InteropServices.RuntimeInformation.OSDescription}; " +
        $".NET {Environment.Version}; {System.Runtime.InteropServices.RuntimeInformation.ProcessArchitecture}; " +
        $"configuração={Configuracao}; processadores lógicos={Environment.ProcessorCount}; repetições={Repeticoes}; coleta técnica desligada; " +
        "aquecimento anterior às medições; tempo médio em ms.";
}
