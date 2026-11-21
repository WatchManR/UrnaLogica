namespace UrnaLogica;

internal sealed record RetratoAvl(string Chave, int Altura, int Fator,
    RetratoAvl? Esquerda, RetratoAvl? Direita);

internal sealed class ArvoreAvl<TChave, TValor>(Action<RegistroTecnico>? registrar = null)
    where TChave : IComparable<TChave>
{
    private sealed class No(TChave chave, TValor valor)
    {
        public TChave Chave { get; } = chave;
        public TValor Valor { get; } = valor;
        public No? Esquerda { get; set; }
        public No? Direita { get; set; }
        public int Altura { get; set; } = 1;
    }

    private No? raiz;
    public int Quantidade { get; private set; }
    public int Rotacoes { get; private set; }
    public int Altura => Medir(raiz);
    private static int Medir(No? no) => no?.Altura ?? 0;
    private static int Fator(No no) => Medir(no.Esquerda) - Medir(no.Direita);
    private static void Atualizar(No no) => no.Altura = 1 + Math.Max(Medir(no.Esquerda), Medir(no.Direita));

    public bool Buscar(TChave chave, out TValor valor)
    {
        No? atual = raiz;
        while (atual is not null)
        {
            int comparacao = chave.CompareTo(atual.Chave);
            if (comparacao == 0)
            {
                valor = atual.Valor;
                registrar?.Invoke(new(nameof(ArvoreAvl<TChave, TValor>), nameof(Buscar),
                    "Busca em AVL", $"Chave encontrada: {chave}."));
                return true;
            }
            atual = comparacao < 0 ? atual.Esquerda : atual.Direita;
        }
        valor = default!;
        registrar?.Invoke(new(nameof(ArvoreAvl<TChave, TValor>), nameof(Buscar),
            "Busca em AVL", $"Chave ausente: {chave}."));
        return false;
    }

    public bool Inserir(TChave chave, TValor valor)
    {
        bool inseriu = false;
        raiz = InserirNo(raiz, chave, valor, ref inseriu);
        if (inseriu) Quantidade++;
        registrar?.Invoke(new(nameof(ArvoreAvl<TChave, TValor>), nameof(Inserir),
            "Inserção balanceada em AVL",
            $"{(inseriu ? "Inserida" : "Duplicada preservada")}: {chave}. Altura={Altura}, nós={Quantidade}."));
        return inseriu;
    }

    private No InserirNo(No? no, TChave chave, TValor valor, ref bool inseriu)
    {
        if (no is null)
        {
            inseriu = true;
            return new(chave, valor);
        }
        int comparacao = chave.CompareTo(no.Chave);
        if (comparacao == 0) return no;
        if (comparacao < 0)
            no.Esquerda = InserirNo(no.Esquerda, chave, valor, ref inseriu);
        else
            no.Direita = InserirNo(no.Direita, chave, valor, ref inseriu);

        Atualizar(no);
        if (Fator(no) > 1)
        {
            if (Fator(no.Esquerda!) < 0) no.Esquerda = GirarEsquerda(no.Esquerda!);
            return GirarDireita(no);
        }
        if (Fator(no) < -1)
        {
            if (Fator(no.Direita!) > 0) no.Direita = GirarDireita(no.Direita!);
            return GirarEsquerda(no);
        }
        return no;
    }

    private No GirarDireita(No no)
    {
        RetratoAvl? antes = registrar is null ? null : Fotografar(no);
        No topo = no.Esquerda!;
        no.Esquerda = topo.Direita;
        topo.Direita = no;
        Atualizar(no);
        Atualizar(topo);
        Rotacoes++;
        registrar?.Invoke(new(nameof(ArvoreAvl<TChave, TValor>), nameof(GirarDireita),
            "Rotação AVL à direita", $"Subárvore de {no.Chave}: fator anterior={antes!.Fator}.",
            ArvoreAntes: antes, ArvoreDepois: Fotografar(topo)));
        return topo;
    }

    private No GirarEsquerda(No no)
    {
        RetratoAvl? antes = registrar is null ? null : Fotografar(no);
        No topo = no.Direita!;
        no.Direita = topo.Esquerda;
        topo.Esquerda = no;
        Atualizar(no);
        Atualizar(topo);
        Rotacoes++;
        registrar?.Invoke(new(nameof(ArvoreAvl<TChave, TValor>), nameof(GirarEsquerda),
            "Rotação AVL à esquerda", $"Subárvore de {no.Chave}: fator anterior={antes!.Fator}.",
            ArvoreAntes: antes, ArvoreDepois: Fotografar(topo)));
        return topo;
    }

    public RetratoAvl? Fotografar() => Fotografar(raiz);
    private static RetratoAvl? Fotografar(No? no) => no is null ? null :
        new(no.Chave.ToString() ?? "", no.Altura, Fator(no), Fotografar(no.Esquerda), Fotografar(no.Direita));
}
