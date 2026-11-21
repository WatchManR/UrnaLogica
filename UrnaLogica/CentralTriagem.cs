namespace UrnaLogica;

internal enum AcaoTriagem { GuardarNaReserva, AceitarDaFila, AceitarDaReserva, DescartarDaFila, RetirarUltimaDaTrilha }
internal sealed record EstadoTriagem(string[] Entrada, string[] Reserva, string[] Trilha, string[] Descartadas);
internal sealed record RespostaAcao(bool Valida, string Mensagem);

internal sealed class CentralTriagem
{
    private readonly Action<RegistroTecnico>? registrar;
    private readonly string[] alvo;
    private readonly string[] originais;
    private Fila<string> entrada;
    private Pilha<string> reserva;
    private ListaLigada<string> trilha;
    private ListaLigada<string> descartadas;
    private readonly Pilha<EstadoTriagem> historico;
    public IReadOnlyList<string> Alvo => Array.AsReadOnly(alvo);
    public int AcoesDesfaziveis => historico.Quantidade;
    public bool Concluida => entrada.Vazia && reserva.Vazia && trilha.Fotografar().SequenceEqual(alvo);

    public CentralTriagem(Action<RegistroTecnico>? registrar = null,
        string[]? evidencias = null, string[]? objetivo = null)
    {
        this.registrar = registrar;
        originais = (evidencias ?? ["E1", "E2", "E3", "E4", "E5", "E6"]).ToArray();
        alvo = (objetivo ?? ["E2", "E4", "E1", "E6"]).ToArray();
        if (originais.Distinct().Count() != originais.Length || alvo.Distinct().Count() != alvo.Length ||
            alvo.Any(e => !originais.Contains(e)))
            throw new ArgumentException("Evidências e objetivo devem ser únicos e compatíveis.");
        historico = new(registrar);
        entrada = new(registrar);
        reserva = new(registrar);
        trilha = new(registrar);
        descartadas = new(registrar);
        foreach (string evidencia in originais) entrada.Enfileirar(evidencia);
    }

    public EstadoTriagem Fotografar() => new(entrada.Itens(), reserva.Fotografar(),
        trilha.Fotografar(), descartadas.Fotografar());

    public RespostaAcao Executar(AcaoTriagem acao)
    {
        string? recusa = Validar(acao);
        if (recusa is not null)
        {
            registrar?.Invoke(new(nameof(CentralTriagem), nameof(Executar), "Validação da custódia", recusa));
            return new(false, recusa);
        }
        historico.Empilhar(Fotografar());
        switch (acao)
        {
            case AcaoTriagem.GuardarNaReserva: reserva.Empilhar(entrada.Desenfileirar()); break;
            case AcaoTriagem.AceitarDaFila: trilha.Inserir(trilha.Quantidade, entrada.Desenfileirar()); break;
            case AcaoTriagem.AceitarDaReserva: trilha.Inserir(trilha.Quantidade, reserva.Desempilhar()); break;
            case AcaoTriagem.DescartarDaFila: descartadas.Inserir(descartadas.Quantidade, entrada.Desenfileirar()); break;
            case AcaoTriagem.RetirarUltimaDaTrilha: reserva.Empilhar(trilha.Remover(trilha.Quantidade - 1)); break;
        }
        registrar?.Invoke(new(nameof(CentralTriagem), nameof(Executar), "Transferência entre estruturas",
            $"{acao}. Trilha={string.Join(" → ", trilha.Fotografar())}"));
        return new(true, Concluida ? "Trilha de custódia concluída." : "Transferência realizada.");
    }

    private string? Validar(AcaoTriagem acao)
    {
        if (!Enum.IsDefined(acao)) return "Ação desconhecida.";
        if (acao == AcaoTriagem.RetirarUltimaDaTrilha)
            return trilha.Quantidade == 0 ? "A trilha está vazia." : null;
        bool daReserva = acao == AcaoTriagem.AceitarDaReserva;
        if (daReserva ? reserva.Vazia : entrada.Vazia) return "A estrutura de origem está vazia.";
        string item = daReserva ? reserva.ConsultarTopo() : entrada.ConsultarInicio();
        if (acao == AcaoTriagem.DescartarDaFila)
            return alvo.Contains(item) ? "Esta evidência é necessária e não pode ser descartada." : null;
        if (acao == AcaoTriagem.GuardarNaReserva)
            return alvo.Contains(item) ? null : "Esta evidência está fora do objetivo. Encaminhe ao descarte.";
        string? proximo = trilha.Quantidade < alvo.Length ? alvo[trilha.Quantidade] : null;
        return item == proximo ? null : $"A próxima evidência deve ser {proximo ?? "nenhuma"}; a origem contém {item}.";
    }

    public RespostaAcao Desfazer()
    {
        if (historico.Vazia) return new(false, "Não há ação para desfazer.");
        EstadoTriagem anterior = historico.Desempilhar();
        Restaurar(anterior);
        registrar?.Invoke(new(nameof(CentralTriagem), nameof(Desfazer), "Desfazer com pilha de estados",
            "Última ação válida desfeita. Fila, reserva, lista e descarte restaurados."));
        return new(true, "Ação desfeita.");
    }
    private void Restaurar(EstadoTriagem estado)
    {
        entrada = new(registrar);
        reserva = new(registrar);
        trilha = new(registrar);
        descartadas = new(registrar);
        foreach (string item in estado.Entrada) entrada.Enfileirar(item);
        for (int i = estado.Reserva.Length - 1; i >= 0; i--) reserva.Empilhar(estado.Reserva[i]);
        foreach (string item in estado.Trilha) trilha.Inserir(trilha.Quantidade, item);
        foreach (string item in estado.Descartadas) descartadas.Inserir(descartadas.Quantidade, item);
    }

    public void Reiniciar()
    {
        while (!historico.Vazia) historico.Desempilhar();
        Restaurar(new(originais.ToArray(), [], [], []));
        registrar?.Invoke(new(nameof(CentralTriagem), nameof(Reiniciar), "Reinício da fase", "Custódia restaurada."));
    }
}
