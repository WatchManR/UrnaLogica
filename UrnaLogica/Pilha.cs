namespace UrnaLogica;

internal sealed class Pilha<T>(Action<RegistroTecnico>? registrar = null)
{
    private sealed class No(T valor, No? proximo)
    {
        public T Valor { get; } = valor;
        public No? Proximo { get; } = proximo;
    }
    private No? topo;
    public int Quantidade { get; private set; }
    public bool Vazia => topo is null;
    public void Empilhar(T valor)
    {
        topo = new(valor, topo);
        Quantidade++;
        registrar?.Invoke(new(nameof(Pilha<T>), nameof(Empilhar), "Pilha LIFO",
            $"Push: {valor}. Quantidade={Quantidade}."));
    }
    public T ConsultarTopo()
    {
        if (topo is null) throw new InvalidOperationException("Pilha vazia.");
        registrar?.Invoke(new(nameof(Pilha<T>), nameof(ConsultarTopo), "Consulta ao topo LIFO",
            $"Topo={topo.Valor}. Quantidade preservada={Quantidade}."));
        return topo.Valor;
    }
    public T Desempilhar()
    {
        T valor = ConsultarTopo();
        topo = topo!.Proximo;
        Quantidade--;
        registrar?.Invoke(new(nameof(Pilha<T>), nameof(Desempilhar), "Pilha LIFO",
            $"Pop: {valor}. Quantidade={Quantidade}."));
        return valor;
    }
    public T[] Fotografar()
    {
        var itens = new T[Quantidade];
        int indice = 0;
        for (No? atual = topo; atual is not null; atual = atual.Proximo) itens[indice++] = atual.Valor;
        return itens;
    }
}
