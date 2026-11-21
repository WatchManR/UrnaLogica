namespace UrnaLogica;

internal sealed class ApresentacaoConsole
{
    public bool ExibirTecnica { get; private set; } = true;
    private int intervalo = 500;
    private bool passoAPasso;
    public Action<RegistroTecnico>? Observador => ExibirTecnica ? MostrarTecnica : null;

    public void MostrarTecnica(RegistroTecnico registro) => Console.WriteLine(registro);

    public void AlternarTecnica()
    {
        ExibirTecnica = !ExibirTecnica;
        Console.WriteLine($"Saída técnica {(ExibirTecnica ? "ativada" : "desativada")}.");
    }

    public void EscolherVelocidade()
    {
        Console.WriteLine("Velocidade: 0 — Sem pausa | 1 — Rápida (100 ms) | 2 — Normal (500 ms)");
        Console.WriteLine("3 — Lenta (1500 ms) | 4 — Passo a passo (Enter)");
        string? escolha = Console.ReadLine()?.Trim();
        if (escolha is not ("0" or "1" or "2" or "3" or "4"))
        {
            Console.WriteLine("Opção inválida. Configuração preservada.");
            return;
        }

        passoAPasso = escolha == "4";
        intervalo = escolha switch { "1" => 100, "2" => 500, "3" => 1500, _ => 0 };
        Console.WriteLine(passoAPasso ? "Modo passo a passo selecionado." : $"Intervalo selecionado: {intervalo} ms.");
    }

    private bool Aguardar()
    {
        if (passoAPasso)
        {
            Console.WriteLine("Enter — Próximo evento | S — Interromper demonstração");
            string? entrada = Console.ReadLine();
            return entrada is not null && !entrada.Trim().Equals("S", StringComparison.OrdinalIgnoreCase);
        }

        if (!Console.IsInputRedirected && intervalo > 0)
            Thread.Sleep(intervalo);
        return true;
    }

    public Estado ExecutarDemo(Estado estado)
    {
        // A coleta ocorre durante a busca. As pausas e a impressão ocorrem depois.
        var registros = new List<RegistroTecnico>();
        Action<RegistroTecnico>? coletar = ExibirTecnica ? registros.Add : null;
        ResultadoBusca resultado = BuscaEmLargura.Resolver(estado, coletar);
        Console.WriteLine(ExibirTecnica
            ? "[JOGO] Busca concluída. Reproduzindo o registro técnico da exploração."
            : "[JOGO] Busca concluída.");
        foreach (RegistroTecnico registro in registros)
        {
            if (!Aguardar())
            {
                Console.WriteLine("[JOGO] Reprodução interrompida. A partida permanece no estado anterior à demo.");
                return estado;
            }
            MostrarTecnica(registro);
        }

        Console.WriteLine($"[JOGO] Estados visitados: {resultado.OrdemDeVisita.Count} | Pico da fila: {resultado.PicoDaFila}");
        Console.WriteLine($"[JOGO] Tempo da busca: {resultado.Tempo.TotalMilliseconds:F3} ms (inclui coleta técnica quando ativada).");
        if (resultado.Rota is not { } rota)
        {
            Console.WriteLine("[JOGO] Nenhuma rota válida encontrada. Estado da partida preservado.");
            return estado;
        }

        Console.WriteLine($"[JOGO] Executando solução. Energia necessária: {rota.Count}.");
        foreach (Local destino in rota)
        {
            if (!Aguardar())
            {
                Console.WriteLine("[JOGO] Demonstração interrompida. Você pode continuar da posição atual.");
                return estado;
            }

            Jogada jogada = MapaDasSecoes.Mover(estado, destino, Observador);
            if (!jogada.Valida)
                throw new InvalidOperationException("A rota do solver produziu uma jogada inválida.");
            estado = jogada.Estado;
            Console.WriteLine($"[JOGO] {MapaDasSecoes.Nome(estado.Posicao)} | Energia: {estado.Energia} | {jogada.Mensagem}");
        }
        return estado;
    }
}
