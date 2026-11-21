using UrnaLogica;

Console.WriteLine("Urna Lógica — Mapa das Seções");
Console.WriteLine("Chegue ao Cofre. A Unidade Leste guarda a pista de autenticação.");

var apresentacao = new ApresentacaoConsole();
Estado estado = MapaDasSecoes.Iniciar(registrar: apresentacao.Observador);
while (true)
{
    Console.WriteLine();
    Console.WriteLine($"Local: {MapaDasSecoes.Nome(estado.Posicao)} | Energia: {estado.Energia}");
    Console.WriteLine(estado.TemPista ? "Pista: coletada" : "Pista: pendente");
    Console.WriteLine(estado.PassagemLiberada ? "Passagem: liberada" : "Passagem: bloqueada");

    if (MapaDasSecoes.Concluido(estado))
        Console.WriteLine("Você chegou ao Cofre. Desafio concluído!");
    else if (estado.Energia == 0)
        Console.WriteLine("Sem energia para continuar.");
    else
        foreach (Local local in MapaDasSecoes.Vizinhos(estado.Posicao))
            Console.WriteLine($"{(int)local} — {MapaDasSecoes.Nome(local)}");

    Console.WriteLine("D — Demo BFS | V — Velocidade | T — Saída técnica | R — Reiniciar | S — Sair");
    string? entrada = Console.ReadLine()?.Trim();
    if (entrada is null || entrada.Equals("S", StringComparison.OrdinalIgnoreCase))
        break;
    if (entrada.Equals("R", StringComparison.OrdinalIgnoreCase))
    {
        estado = MapaDasSecoes.Iniciar(registrar: apresentacao.Observador);
        continue;
    }

    if (entrada.Equals("D", StringComparison.OrdinalIgnoreCase))
    {
        estado = apresentacao.ExecutarDemo(estado);
        continue;
    }

    if (entrada.Equals("V", StringComparison.OrdinalIgnoreCase))
    {
        apresentacao.EscolherVelocidade();
        continue;
    }
    if (entrada.Equals("T", StringComparison.OrdinalIgnoreCase))
    {
        apresentacao.AlternarTecnica();
        continue;
    }

    if (!int.TryParse(entrada, out int codigo) || !Enum.IsDefined((Local)codigo))
    {
        Console.WriteLine("Opção inválida. Use o número de um destino ou D/V/T/R/S.");
        continue;
    }

    Jogada jogada = MapaDasSecoes.Mover(estado, (Local)codigo, apresentacao.Observador);
    estado = jogada.Estado;
    Console.WriteLine(jogada.Mensagem);
}
