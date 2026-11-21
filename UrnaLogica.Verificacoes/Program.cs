using System.Text.Json;
using UrnaLogica;

int verificacoes = 0;
var grupos = new List<string>();
void Conferir(bool condicao, string motivo)
{
    verificacoes++;
    if (!condicao) throw new InvalidOperationException(motivo);
}
void Lanca<T>(Action acao) where T : Exception
{
    bool lancou = false;
    try { acao(); } catch (T) { lancou = true; }
    Conferir(lancou, $"Esperava {typeof(T).Name}.");
}
bool Mesmo(EstadoTriagem a, EstadoTriagem b) => a.Entrada.SequenceEqual(b.Entrada) &&
    a.Reserva.SequenceEqual(b.Reserva) && a.Trilha.SequenceEqual(b.Trilha) && a.Descartadas.SequenceEqual(b.Descartadas);
AcaoTriagem[] solucaoTriagem =
[
    AcaoTriagem.GuardarNaReserva, AcaoTriagem.AceitarDaFila, AcaoTriagem.DescartarDaFila,
    AcaoTriagem.AceitarDaFila, AcaoTriagem.AceitarDaReserva,
    AcaoTriagem.DescartarDaFila, AcaoTriagem.AceitarDaFila
];

void Testar(string nome, Action teste)
{
    teste();
    grupos.Add(nome);
    Console.WriteLine($"OK · {nome}");
}

try
{
    Testar("Registros e ordenação", () =>
    {
        Conferir(DadosRegistros.Gerar(30, 2042).SequenceEqual(DadosRegistros.Gerar(30, 2042)), "Seed não reproduzível.");
        Registro[] registros = DadosRegistros.Gerar(20, 1);
        DadosRegistros.ValidarIds(registros);
        Lanca<ArgumentException>(() => DadosRegistros.ValidarIds([registros[0], registros[0]]));
        foreach (int tamanho in Enumerable.Range(0, 60))
        {
            var random = new Random(tamanho + 4);
            int[] original = Enumerable.Range(0, tamanho).Select(_ => random.Next(-5, 6)).ToArray();
            foreach (int[] dados in new[] { original, original.Order().ToArray(), original.OrderDescending().ToArray() })
                foreach (AlgoritmoOrdenacao algoritmo in Enum.GetValues<AlgoritmoOrdenacao>())
                {
                    var resultado = Ordenador.Ordenar(dados, algoritmo, (a, b) => a.CompareTo(b));
                    Conferir(resultado.Itens.SequenceEqual(dados.Order()), $"Ordenação inválida em {algoritmo}.");
                    Conferir(resultado.Comparacoes >= 0 && resultado.Movimentacoes >= 0, "Contagem negativa.");
                }
        }
        foreach (AlgoritmoOrdenacao algoritmo in Enum.GetValues<AlgoritmoOrdenacao>())
        {
            var ordenado = Ordenador.Ordenar(registros, algoritmo,
                (a, b) => DadosRegistros.Comparar(a, b, CriterioRegistro.ZonaSecaoHorario)).Itens;
            var esperado = registros.OrderBy(r => r.Zona).ThenBy(r => r.Secao).ThenBy(r => r.Horario).ToArray();
            Conferir(ordenado.Select(r => (r.Zona, r.Secao, r.Horario))
                .SequenceEqual(esperado.Select(r => (r.Zona, r.Secao, r.Horario))), "Chave composta incorreta.");
            Conferir(ordenado.ToHashSet().SetEquals(registros), "Registro perdido/duplicado.");
        }
    });
    Testar("Critérios alternativos e preservação do vetor", () =>
    {
        Registro[] dados = DadosRegistros.Gerar(45, 71);
        Registro[] copia = dados.ToArray();
        foreach (CriterioRegistro criterio in Enum.GetValues<CriterioRegistro>())
            foreach (AlgoritmoOrdenacao algoritmo in Enum.GetValues<AlgoritmoOrdenacao>())
            {
                var resultado = Ordenador.Ordenar(dados, algoritmo, (a, b) => DadosRegistros.Comparar(a, b, criterio));
                Conferir(DadosRegistros.EstaOrdenado(resultado.Itens, criterio), "Critério alternativo.");
                Conferir(dados.SequenceEqual(copia), "Vetor de entrada foi alterado.");
            }
        DadosRegistros.ValidarIds([]);
        Conferir(DadosRegistros.Gerar(0, 1).Length == 0, "Carga vazia.");
    });
    Testar("Fila, pilha e lista ligada", () =>
    {
        var eventos = new List<RegistroTecnico>();
        var fila = new Fila<int>(eventos.Add);
        var pilha = new Pilha<int>();
        Lanca<InvalidOperationException>(() => fila.Desenfileirar());
        Lanca<InvalidOperationException>(() => pilha.Desempilhar());
        Conferir(fila.Vazia && pilha.Vazia, "Estruturas inicialmente não vazias.");
        for (int i = 0; i < 30; i++) { fila.Enfileirar(i); pilha.Empilhar(i); }
        Conferir(fila.ConsultarInicio() == 0 && pilha.ConsultarTopo() == 29, "Consulta incorreta.");
        Conferir(eventos.First(e => e.ItensFila is not null).ItensFila!.Count == 1, "Fotografia da fila foi alterada.");
        for (int i = 0; i < 30; i++)
        {
            Conferir(fila.Desenfileirar() == i, "FIFO violada.");
            Conferir(pilha.Desempilhar() == 29 - i, "LIFO violada.");
        }
        fila.Enfileirar(99);
        Conferir(fila.Desenfileirar() == 99 && fila.Vazia, "Reutilização da fila vazia falhou.");
        var lista = new ListaLigada<string>();
        Lanca<InvalidOperationException>(() => _ = lista.Primeiro);
        lista.Inserir(0, "A"); lista.Inserir(1, "C"); lista.Inserir(1, "B");
        Conferir(lista.Fotografar().SequenceEqual(["A", "B", "C"]), "Inserção início/meio/fim falhou.");
        Conferir(lista.Primeiro == "A" && lista.Ultimo == "C" && lista.Buscar("B") == 1, "Consulta lista.");
        Conferir(lista.Buscar("X") == -1, "Busca inexistente.");
        Conferir(lista.Remover(1) == "B" && lista.Remover(1) == "C" && lista.Remover(0) == "A", "Remoções.");
        Lanca<ArgumentOutOfRangeException>(() => lista.Remover(0));
        lista.Inserir(0, "Z");
        Conferir(lista.Primeiro == "Z" && lista.Ultimo == "Z", "Reutilização da lista vazia.");
    });
    Testar("AVL e quatro tipos de rotação", () =>
    {
        foreach (int[] chaves in new[] { new[] { 30, 20, 10 }, new[] { 10, 20, 30 },
            new[] { 30, 10, 20 }, new[] { 10, 30, 20 } })
        {
            var eventos = new List<RegistroTecnico>();
            var avl = new ArvoreAvl<int, string>(eventos.Add);
            foreach (int chave in chaves) Conferir(avl.Inserir(chave, chave.ToString()), "Inserção AVL.");
            Conferir(avl.Fotografar()!.Chave == "20", "Raiz após rotação.");
            Conferir(avl.Rotacoes == (chaves[0] == 30 && chaves[1] == 10 || chaves[0] == 10 && chaves[1] == 30 ? 2 : 1),
                "Quantidade de rotações.");
            Conferir(eventos.Any(e => e.ArvoreAntes is not null && e.ArvoreDepois is not null), "Evidência de rotação ausente.");
            Conferir(!avl.Inserir(20, "novo") && avl.Quantidade == 3, "Chave duplicada.");
            Conferir(avl.Buscar(20, out string valor) && valor == "20", "Valor original não preservado.");
            Conferir(!avl.Buscar(99, out _), "Busca inexistente.");
        }
        var arvore = new ArvoreAvl<int, int>();
        var random = new Random(42);
        foreach (int chave in Enumerable.Range(0, 500).OrderBy(_ => random.Next())) arvore.Inserir(chave, chave);
        (int altura, int minimo, int maximo, int quantidade) Validar(RetratoAvl? no)
        {
            if (no is null) return (0, int.MaxValue, int.MinValue, 0);
            var e = Validar(no.Esquerda); var d = Validar(no.Direita);
            int chave = int.Parse(no.Chave);
            Conferir(no.Altura == 1 + Math.Max(e.altura, d.altura) &&
                no.Fator == e.altura - d.altura && Math.Abs(no.Fator) <= 1, "Invariante de altura/balanceamento.");
            Conferir(e.quantidade == 0 || e.maximo < chave, "Ordem esquerda.");
            Conferir(d.quantidade == 0 || d.minimo > chave, "Ordem direita.");
            return (no.Altura, Math.Min(chave, e.minimo), Math.Max(chave, d.maximo), 1 + e.quantidade + d.quantidade);
        }
        Conferir(Validar(arvore.Fotografar()).quantidade == 500, "Nós perdidos.");
        for (int i = 0; i < 500; i++) Conferir(arvore.Buscar(i, out int valor) && valor == i, "Busca AVL aleatória.");
    });
    Testar("Triagem, conservação e desfazer", () =>
    {
        var triagem = new CentralTriagem();
        EstadoTriagem inicial = triagem.Fotografar();
        Conferir(!triagem.Executar(AcaoTriagem.AceitarDaFila).Valida, "Aceitou E1 antes de E2.");
        Conferir(Mesmo(inicial, triagem.Fotografar()) && triagem.AcoesDesfaziveis == 0, "Jogada inválida alterou estado.");
        Conferir(!triagem.Executar(AcaoTriagem.DescartarDaFila).Valida, "Descartou evidência obrigatória.");
        var estados = new List<EstadoTriagem>();
        foreach (AcaoTriagem acao in solucaoTriagem)
        {
            estados.Add(triagem.Fotografar());
            Conferir(triagem.Executar(acao).Valida, "Solução manual recusada.");
            EstadoTriagem s = triagem.Fotografar();
            Conferir(s.Entrada.Concat(s.Reserva).Concat(s.Trilha).Concat(s.Descartadas)
                .Order().SequenceEqual(new[] { "E1", "E2", "E3", "E4", "E5", "E6" }), "Evidência perdida.");
        }
        Conferir(triagem.Concluida, "Triagem incompleta.");
        EstadoTriagem concluido = triagem.Fotografar();
        Conferir(triagem.Executar(AcaoTriagem.RetirarUltimaDaTrilha).Valida &&
            !triagem.Concluida && triagem.Fotografar().Reserva.SequenceEqual(["E6"]), "Remoção de custódia.");
        Conferir(triagem.Desfazer().Valida && Mesmo(concluido, triagem.Fotografar()), "Undo da remoção.");

        for (int i = estados.Count - 1; i >= 0; i--)
        {
            Conferir(triagem.Desfazer().Valida && Mesmo(estados[i], triagem.Fotografar()), "Undo não restaurou posições.");
        }
        Conferir(!triagem.Desfazer().Valida && Mesmo(inicial, triagem.Fotografar()), "Undo vazio.");
        triagem.Executar(AcaoTriagem.GuardarNaReserva);
        triagem.Reiniciar();
        Conferir(Mesmo(inicial, triagem.Fotografar()) && triagem.AcoesDesfaziveis == 0, "Reinício da triagem.");
    });
    Testar("Grafo e regras das portas", () =>
    {
        var grafo = new Grafo(new Dictionary<Local, Local[]>
        {
            [Local.Central] = [Local.ArquivoNorte, Local.ArquivoNorte],
            [Local.ArquivoNorte] = [Local.Central], [Local.Cofre] = []
        });
        Conferir(grafo.Vizinhos(Local.Central).Count == 1, "Vizinhos duplicados.");
        Conferir(grafo.Vizinhos(Local.Cofre).Count == 0, "Vértice isolado.");
        Lanca<ArgumentException>(() => new Grafo(new Dictionary<Local, Local[]> { [Local.Central] = [Local.Cofre] }));
        Conferir(MapaDasSecoes.Locais(CenarioMapa.Ampliado).Count() == 8, "Mapa ampliado sem oito vértices.");
        Conferir(MapaDasSecoes.Locais(CenarioMapa.Ampliado)
            .Sum(v => MapaDasSecoes.Vizinhos(v, CenarioMapa.Ampliado).Count()) / 2 == 11, "Número de arestas.");

        Estado norte = MapaDasSecoes.Mover(MapaDasSecoes.Iniciar(), Local.ArquivoNorte).Estado;
        Jogada bloqueada = MapaDasSecoes.Mover(norte, Local.PostoDeValidacao);
        Conferir(!bloqueada.Valida && bloqueada.Estado == norte, "Porta de autenticação ignorada.");
        Estado posto = new(Local.PostoDeValidacao, true, true, 4, Cenario: CenarioMapa.Ampliado);
        Conferir(!MapaDasSecoes.Mover(posto, Local.UnidadeOeste).Valida, "Porta Oeste ignorada.");
        Conferir(!MapaDasSecoes.Mover(posto, Local.CentroDeValidacao).Valida, "Centro aceitou falta de sequência.");
        Conferir(norte.CompareTo(norte with { TemPista = true }) != 0, "Colisão de pistas.");
        Conferir(norte.CompareTo(norte with { Energia = 1 }) != 0, "Colisão de energia.");
        Conferir(norte.CompareTo(norte with { PassagemLiberada = true }) != 0, "Colisão de porta.");
        Conferir(!MapaDasSecoes.Mover(norte with { Energia = 0 }, Local.Central).Valida, "Movimento sem energia.");
    });
    Testar("BFS, DFS, estados e reprodução", () =>
    {
        foreach (CenarioMapa cenario in Enum.GetValues<CenarioMapa>())
            foreach (int energia in Enumerable.Range(0, 14))
            {
                Estado inicio = MapaDasSecoes.Iniciar(energia, cenario: cenario);
                int minimo = -1;
                var filaOracle = new Queue<(Estado Estado, int Custo)>();
                var descobertos = new HashSet<Estado> { inicio };
                filaOracle.Enqueue((inicio, 0));
                while (filaOracle.Count > 0)
                {
                    var atual = filaOracle.Dequeue();
                    if (MapaDasSecoes.Concluido(atual.Estado)) { minimo = atual.Custo; break; }
                    foreach (Local vizinho in MapaDasSecoes.Vizinhos(atual.Estado.Posicao, cenario))
                    {
                        Jogada jogada = MapaDasSecoes.Mover(atual.Estado, vizinho);
                        if (jogada.Valida && descobertos.Add(jogada.Estado))
                            filaOracle.Enqueue((jogada.Estado, atual.Custo + 1));
                    }
                }
                ResultadoBusca bfs = BuscaEmLargura.Resolver(inicio);
                ResultadoBusca dfs = BuscaEmProfundidade.Resolver(inicio);
                Conferir((bfs.Rota?.Count ?? -1) == minimo, "BFS divergiu do oráculo independente.");
                Conferir((dfs.Rota is null) == (minimo == -1), "DFS perdeu uma solução.");
                foreach (ResultadoBusca resultado in new[] { bfs, dfs })
                {
                    Conferir(resultado.OrdemDeVisita.Distinct().Count() == resultado.OrdemDeVisita.Count, "Estado expandido duas vezes.");
                    Conferir(resultado.Exploracao.Count == resultado.EstadosDescobertos - 1, "Árvore de exploração inconsistente.");
                    Estado atual = inicio;
                    if (resultado.Rota is { } rota)
                    {
                        foreach (Local local in rota)
                        {
                            Jogada jogada = MapaDasSecoes.Mover(atual, local);
                            Conferir(jogada.Valida, "Solver produziu ação inválida.");
                            atual = jogada.Estado;
                        }
                        Conferir(MapaDasSecoes.Concluido(atual), "Solver não chegou ao destino.");
                    }
                }
            }
        foreach (EstrategiaBusca estrategia in Enum.GetValues<EstrategiaBusca>())
        {
            foreach (bool tecnico in new[] { false, true })
            {
                Estado atual = MapaDasSecoes.Iniciar();
                var demo = new SequenciaDemo(atual, tecnico, estrategia);
                int registros = 0;
                while (!demo.Terminou)
                {
                    PassoDemo passo = demo.Avancar()!;
                    if (passo.Registro is not null) registros++;
                    if (passo.Destino is Local local)
                    {
                        Jogada jogada = MapaDasSecoes.Mover(atual, local);
                        Conferir(jogada.Valida, "Reprodução gerou ação inválida.");
                        atual = jogada.Estado;
                    }
                }
                Conferir(MapaDasSecoes.Concluido(atual), "Demo incompleta.");
                Conferir(tecnico ? registros > 0 : registros == 0, "Saída técnica ignorada.");
                Conferir(demo.Avancar() is null, "Demo avançou além do fim.");
            }
        }
        var visita = BuscaEmLargura.Resolver(MapaDasSecoes.Iniciar()).OrdemDeVisita;
        Conferir(visita.Take(4).Select(e => e.Posicao)
            .SequenceEqual(new[] { Local.Central, Local.ArquivoNorte, Local.Central, Local.UnidadeLeste }), "Ordem BFS inicial.");
    });
    Testar("Integração das cinco etapas", () =>
    {
        var sessao = new SessaoAuditoria();
        Conferir(!sessao.Auditar().Consistente, "Auditoria aceitou partida inicial.");
        sessao.OrdenarArquivo(AlgoritmoOrdenacao.MergeSort, CriterioRegistro.ZonaSecaoHorario);
        foreach (AcaoTriagem acao in solucaoTriagem) Conferir(sessao.Triagem.Executar(acao).Valida, "Integração triagem.");
        ResultadoBusca rota = BuscaEmLargura.Resolver(sessao.EstadoMapa);
        foreach (Local local in rota.Rota!) Conferir(sessao.Mover(local).Valida, "Integração mapa.");
        Conferir(!sessao.ResolverEnigmaCofre(true).Valida, "Cofre aceitou resposta errada.");
        Conferir(sessao.ResolverEnigmaCofre(false).Valida, "Cofre recusou resposta certa.");
        RelatorioAuditoria relatorio = sessao.Auditar();
        Conferir(relatorio.Consistente && relatorio.Evidencias.All(e => e.Valida), "Partida válida rejeitada.");
        Conferir(relatorio.Evidencias.Select(e => e.Item).SequenceEqual(relatorio.Evidencias.Select(e => e.Item).Order(StringComparer.Ordinal)),
            "Ordenação da auditoria.");
        sessao.OrdenarArquivo(AlgoritmoOrdenacao.QuickSort, CriterioRegistro.ZonaSecaoHorario);
        Conferir(!sessao.Triagem.Concluida && sessao.Triagem.AcoesDesfaziveis == 0, "Reordenação deve reiniciar custódia.");
        foreach (AcaoTriagem acao in solucaoTriagem) sessao.Triagem.Executar(acao);
        Conferir(sessao.Auditar().Consistente, "Nova custódia não recuperou a auditoria.");
        sessao.Triagem.Desfazer();
        Conferir(!sessao.Auditar().Consistente, "Auditoria antiga persistiu após undo.");
        sessao.GerarArquivo(30, 2042);
        Conferir(!sessao.ArquivoValido && !sessao.Triagem.Concluida, "Nova geração não invalidou lote/custódia.");
        sessao.ReiniciarMapa(CenarioMapa.Ampliado);
        Conferir(!sessao.MapaConcluido && sessao.EstadoMapa.Energia == 12, "Reinício mapa.");
    });

    IReadOnlyList<MedicaoBusca> buscas = Experimentos.CompararBuscas();
    IReadOnlyList<MedicaoOrdenacao> ordenacoes = Experimentos.CompararOrdenacoes();
    Conferir(buscas.Count == 4 && ordenacoes.Count == 9, "Conjuntos de experimentos incompletos.");
    Console.WriteLine($"{verificacoes} verificações passaram em {grupos.Count} grupos.");
    Console.WriteLine(Experimentos.Ambiente);
    if (args.Length > 0)
    {
        string caminho = Path.GetFullPath(args[0]);
        Directory.CreateDirectory(Path.GetDirectoryName(caminho)!);
        File.WriteAllText(caminho, JsonSerializer.Serialize(new
        {
            GeradoEm = DateTimeOffset.Now, Ambiente = Experimentos.Ambiente,
            Verificacoes = verificacoes, Grupos = grupos, Buscas = buscas, Ordenacoes = ordenacoes
        }, new JsonSerializerOptions { WriteIndented = true }));
    }
}
catch (Exception erro)
{
    Console.Error.WriteLine($"FALHA após {verificacoes} verificações: {erro}");
    Environment.ExitCode = 1;
}
