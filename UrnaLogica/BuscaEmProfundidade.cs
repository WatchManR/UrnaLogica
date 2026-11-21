using System.Diagnostics;

namespace UrnaLogica;

internal static class BuscaEmProfundidade
{
    public static ResultadoBusca Resolver(Estado inicial, Action<RegistroTecnico>? registrar = null)
    {
        var relogio = Stopwatch.StartNew();
        var visitados = new ArvoreAvl<Estado, Estado?>(registrar);
        var ordem = new List<Estado>();
        var exploracao = new List<LigacaoBusca>();
        int pico = 0;
        visitados.Inserir(inicial, null);
        Estado? final = Visitar(inicial, 1);
        IReadOnlyList<Local>? rota = final is null ? null : BuscaEmLargura.Reconstruir(final, visitados, registrar);
        relogio.Stop();
        registrar?.Invoke(new(nameof(BuscaEmProfundidade), nameof(Resolver), "DFS: conclusão",
            rota is null ? "Exploração esgotada. Nenhuma solução." : $"Solução com {rota.Count} movimentos."));
        return new(rota, ordem, pico, relogio.Elapsed, visitados.Altura, visitados.Rotacoes,
            visitados.Fotografar(), exploracao, EstrategiaBusca.DFS, visitados.Quantidade);

        Estado? Visitar(Estado atual, int profundidade)
        {
            // Caso-base de sucesso. O custo estritamente crescente limita a profundidade.
            ordem.Add(atual);
            pico = Math.Max(pico, profundidade);
            registrar?.Invoke(new(nameof(BuscaEmProfundidade), nameof(Visitar),
                "DFS recursiva", $"Profundidade={profundidade}. Estado={atual}", EstadoAtual: atual));
            if (MapaDasSecoes.Concluido(atual)) return atual;
            foreach (Local destino in MapaDasSecoes.Vizinhos(atual.Posicao, atual.Cenario))
            {
                Jogada jogada = MapaDasSecoes.Mover(atual, destino, registrar);
                if (!jogada.Valida || !visitados.Inserir(jogada.Estado, atual)) continue;
                exploracao.Add(new(atual, jogada.Estado));
                Estado? encontrado = Visitar(jogada.Estado, profundidade + 1);
                if (encontrado is not null) return encontrado;
            }
            // Caso-base de esgotamento: sem sucessores inéditos válidos.
            registrar?.Invoke(new(nameof(BuscaEmProfundidade), nameof(Visitar),
                "Retorno recursivo", $"Retornando sem solução de {atual}."));
            return null;
        }
    }
}
