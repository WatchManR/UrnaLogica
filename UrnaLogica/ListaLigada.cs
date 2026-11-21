namespace UrnaLogica;

internal sealed class ListaLigada<T>(Action<RegistroTecnico>? registrar = null)
{
    private sealed class No(T valor)
    {
        public T Valor { get; } = valor;
        public No? Proximo { get; set; }
    }
    private No? inicio;
    private No? fim;
    public int Quantidade { get; private set; }
    public T Primeiro => inicio is null ? throw new InvalidOperationException("Lista vazia.") : inicio.Valor;
    public T Ultimo => fim is null ? throw new InvalidOperationException("Lista vazia.") : fim.Valor;
    public void Inserir(int posicao, T valor)
    {
        if (posicao < 0 || posicao > Quantidade) throw new ArgumentOutOfRangeException(nameof(posicao));
        var novo = new No(valor);
        if (posicao == 0) { novo.Proximo = inicio; inicio = novo; }
        else
        {
            No anterior = NoNaPosicao(posicao - 1);
            novo.Proximo = anterior.Proximo;
            anterior.Proximo = novo;
        }
        if (posicao == Quantidade) fim = novo;
        Quantidade++;
        registrar?.Invoke(new(nameof(ListaLigada<T>), nameof(Inserir), "Lista simplesmente ligada",
            $"Inserido {valor} na posição {posicao}. Quantidade={Quantidade}."));
    }
    public T Remover(int posicao)
    {
        if (posicao < 0 || posicao >= Quantidade) throw new ArgumentOutOfRangeException(nameof(posicao));
        No removido;
        if (posicao == 0) { removido = inicio!; inicio = inicio!.Proximo; }
        else
        {
            No anterior = NoNaPosicao(posicao - 1);
            removido = anterior.Proximo!;
            anterior.Proximo = removido.Proximo;
            if (removido == fim) fim = anterior;
        }
        Quantidade--;
        if (Quantidade == 0) fim = null;
        registrar?.Invoke(new(nameof(ListaLigada<T>), nameof(Remover), "Lista simplesmente ligada",
            $"Removido {removido.Valor} da posição {posicao}. Quantidade={Quantidade}."));
        return removido.Valor;
    }
    private No NoNaPosicao(int posicao)
    {
        No atual = inicio!;
        for (int i = 0; i < posicao; i++) atual = atual.Proximo!;
        return atual;
    }
    public int Buscar(T valor)
    {
        int indice = 0;
        for (No? atual = inicio; atual is not null; atual = atual.Proximo)
        {
            if (EqualityComparer<T>.Default.Equals(atual.Valor, valor))
            {
                registrar?.Invoke(new(nameof(ListaLigada<T>), nameof(Buscar), "Busca sequencial",
                    $"Elemento {valor} encontrado na posição {indice}."));
                return indice;
            }
            indice++;
        }
        registrar?.Invoke(new(nameof(ListaLigada<T>), nameof(Buscar), "Busca sequencial", $"Elemento {valor} ausente."));
        return -1;
    }
    public T[] Fotografar()
    {
        var itens = new T[Quantidade];
        int indice = 0;
        for (No? atual = inicio; atual is not null; atual = atual.Proximo) itens[indice++] = atual.Valor;
        return itens;
    }
}
