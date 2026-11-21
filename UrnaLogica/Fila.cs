namespace UrnaLogica;

internal sealed class Fila<T>(Action<RegistroTecnico>? registrar = null)
{
    private sealed class No(T valor)
    {
        public T Valor { get; } = valor;
        public No? Proximo { get; set; }
    }

    private No? inicio;
    private No? fim;
    public int Quantidade { get; private set; }
    public bool Vazia => inicio is null;

    public void Enfileirar(T valor)
    {
        var novo = new No(valor);
        if (fim is null)
            inicio = novo;
        else
            fim.Proximo = novo;

        fim = novo;
        Quantidade++;
        registrar?.Invoke(new(nameof(Fila<T>), nameof(Enfileirar), "Fila FIFO encadeada",
            $"Inserido no fim: {RegistroTecnico.Descrever(valor)}. Quantidade={Quantidade}.", ItensFila: Fotografar()));
    }

    public T[] Itens()
    {
        var itens = new T[Quantidade];
        int indice = 0;
        for (No? atual = inicio; atual is not null; atual = atual.Proximo)
            itens[indice++] = atual.Valor;
        return itens;
    }

    private IReadOnlyList<string> Fotografar()
    {
        var itens = new List<string>(Quantidade);
        for (No? atual = inicio; atual is not null; atual = atual.Proximo)
            itens.Add(RegistroTecnico.Descrever(atual.Valor));
        return itens;
    }

    public T ConsultarInicio()
    {
        if (inicio is null)
        {
            registrar?.Invoke(new(nameof(Fila<T>), nameof(ConsultarInicio), "Consulta FIFO",
                "Operação recusada: fila vazia."));
            throw new InvalidOperationException("Fila vazia.");
        }

        registrar?.Invoke(new(nameof(Fila<T>), nameof(ConsultarInicio), "Consulta FIFO sem remoção",
            RegistroTecnico.Descrever(inicio.Valor)));
        return inicio.Valor;
    }

    public T Desenfileirar()
    {
        T valor = ConsultarInicio();
        inicio = inicio!.Proximo;
        if (inicio is null)
            fim = null;

        Quantidade--;
        registrar?.Invoke(new(nameof(Fila<T>), nameof(Desenfileirar), "Fila FIFO encadeada",
            $"Removido do início: {RegistroTecnico.Descrever(valor)}. Quantidade={Quantidade}.", ItensFila: Fotografar()));
        return valor;
    }
}
