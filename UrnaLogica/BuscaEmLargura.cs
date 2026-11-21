using System.Diagnostics;

namespace UrnaLogica;

internal enum EstrategiaBusca { BFS, DFS }
internal sealed record LigacaoBusca(Estado Origem, Estado Destino);
internal sealed record ResultadoBusca(
    IReadOnlyList<Local>? Rota, IReadOnlyList<Estado> OrdemDeVisita, int PicoDaFila, TimeSpan Tempo,
    int AlturaAvl, int RotacoesAvl, RetratoAvl? Arvore, IReadOnlyList<LigacaoBusca> Exploracao,
    EstrategiaBusca Estrategia, int EstadosDescobertos);

internal static class BuscaEmLargura
{
    public static ResultadoBusca Resolver(Estado inicial, Action<RegistroTecnico>? registrar = null)
    {
        var relogio = Stopwatch.StartNew();
        var fila = new Fila<Estado>(registrar);
        var visitados = new ArvoreAvl<Estado, Estado?>(registrar);
        var ordem = new List<Estado>();
        var exploracao = new List<LigacaoBusca>();
        visitados.Inserir(inicial, null);
        fila.Enfileirar(inicial);
        int pico = 1;
        while (!fila.Vazia)
        {
            Estado atual = fila.Desenfileirar();
            ordem.Add(atual);
            registrar?.Invoke(new(nameof(BuscaEmLargura), nameof(Resolver),
                "BFS: exploração em largura", $"Expandindo {atual}", EstadoAtual: atual));
            if (MapaDasSecoes.Concluido(atual))
                return Finalizar(Reconstruir(atual, visitados, registrar));
            foreach (Local destino in MapaDasSecoes.Vizinhos(atual.Posicao, atual.Cenario))
            {
                Jogada jogada = MapaDasSecoes.Mover(atual, destino, registrar);
                if (!jogada.Valida) continue;
                if (visitados.Inserir(jogada.Estado, atual))
                {
                    exploracao.Add(new(atual, jogada.Estado));
                    fila.Enfileirar(jogada.Estado);
                }
                else
                    registrar?.Invoke(new(nameof(BuscaEmLargura), nameof(Resolver),
                        "Controle de visitados com AVL", $"Repetição descartada: {jogada.Estado}"));
            }
            pico = Math.Max(pico, fila.Quantidade);
        }
        return Finalizar(null);

        ResultadoBusca Finalizar(IReadOnlyList<Local>? rota)
        {
            relogio.Stop();
            registrar?.Invoke(new(nameof(BuscaEmLargura), nameof(Resolver), "BFS: conclusão",
                rota is null ? "Fila esgotada. Nenhuma solução." : $"Caminho com {rota.Count} movimentos."));
            return new(rota, ordem, pico, relogio.Elapsed, visitados.Altura, visitados.Rotacoes,
                visitados.Fotografar(), exploracao, EstrategiaBusca.BFS, visitados.Quantidade);
        }
    }

    internal static List<Local> Reconstruir(Estado final, ArvoreAvl<Estado, Estado?> visitados,
        Action<RegistroTecnico>? registrar)
    {
        var rota = new List<Local>();
        Estado atual = final;
        while (visitados.Buscar(atual, out Estado? anterior) && anterior is not null)
        {
            rota.Add(atual.Posicao);
            atual = anterior;
        }
        rota.Reverse();
        registrar?.Invoke(new(nameof(BuscaEmLargura), nameof(Reconstruir),
            "Encadeamento de predecessores", $"Caminho reconstruído: {rota.Count} movimentos."));
        return rota;
    }
}
