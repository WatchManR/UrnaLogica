using System.Diagnostics;

namespace UrnaLogica;

internal enum AlgoritmoOrdenacao { BubbleSort, MergeSort, QuickSort }
internal enum CriterioRegistro { ZonaSecaoHorario, Horario, Identificador }
internal sealed record Registro(string Id, int Zona, int Secao, int Opcao, int Horario, string Status)
{
    public string Hora => TimeSpan.FromSeconds(Horario).ToString(@"hh\:mm\:ss");
}
internal sealed record ResultadoOrdenacao<T>(T[] Itens, long Comparacoes, long Movimentacoes, TimeSpan Tempo);

internal static class DadosRegistros
{
    public static Registro[] Gerar(int quantidade, int seed)
    {
        if (quantidade < 0) throw new ArgumentOutOfRangeException(nameof(quantidade));
        var aleatorio = new Random(seed);
        var dados = new Registro[quantidade];
        for (int i = 0; i < quantidade; i++)
            dados[i] = new($"VR-{i + 1:00000}", aleatorio.Next(1, 4), aleatorio.Next(1, 5),
                aleatorio.Next(20, 25), 18 * 3600 + aleatorio.Next(0, 120), "PENDENTE");
        // Fisher-Yates usa a mesma fonte pseudoaleatória da geração.
        for (int i = dados.Length - 1; i > 0; i--)
        {
            int j = aleatorio.Next(i + 1);
            (dados[i], dados[j]) = (dados[j], dados[i]);
        }
        return dados;
    }

    public static int Comparar(Registro a, Registro b, CriterioRegistro criterio) => criterio switch
    {
        CriterioRegistro.ZonaSecaoHorario => (a.Zona, a.Secao, a.Horario).CompareTo((b.Zona, b.Secao, b.Horario)),
        CriterioRegistro.Horario => a.Horario.CompareTo(b.Horario),
        _ => StringComparer.Ordinal.Compare(a.Id, b.Id)
    };

    public static void ValidarIds(IEnumerable<Registro> registros)
    {
        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (Registro registro in registros)
            if (string.IsNullOrWhiteSpace(registro.Id) || !ids.Add(registro.Id))
                throw new ArgumentException("Os identificadores devem ser únicos e preenchidos.");
    }

    public static bool EstaOrdenado(IReadOnlyList<Registro> dados, CriterioRegistro criterio)
    {
        for (int i = 1; i < dados.Count; i++)
            if (Comparar(dados[i - 1], dados[i], criterio) > 0) return false;
        return true;
    }
}

internal static class Ordenador
{
    public static ResultadoOrdenacao<T> Ordenar<T>(IReadOnlyList<T> entrada, AlgoritmoOrdenacao algoritmo,
        Comparison<T> comparar, Action<RegistroTecnico>? registrar = null)
    {
        T[] dados = entrada.ToArray();
        long comparacoes = 0, movimentos = 0;
        var relogio = Stopwatch.StartNew();
        int Comparar(T a, T b) { comparacoes++; return comparar(a, b); }
        void Trocar(int a, int b)
        {
            if (a == b) return;
            T temporario = dados[a];
            dados[a] = dados[b];
            dados[b] = temporario;
            movimentos += 3;
        }
        void Registrar(string metodo, string resultado) => registrar?.Invoke(new(nameof(Ordenador),
            metodo, algoritmo.ToString(), resultado));

        void Bubble()
        {
            for (int fim = dados.Length - 1; fim > 0; fim--)
            {
                bool trocou = false;
                for (int j = 0; j < fim; j++)
                    if (Comparar(dados[j], dados[j + 1]) > 0) { Trocar(j, j + 1); trocou = true; }
                Registrar(nameof(Bubble), $"Passagem concluída. Limite={fim}, houve troca={trocou}.");
                if (!trocou) break;
            }
        }
        var auxiliar = algoritmo == AlgoritmoOrdenacao.MergeSort ? new T[dados.Length] : [];
        void Merge(int inicio, int fim)
        {
            if (fim - inicio < 2) return;
            int meio = inicio + (fim - inicio) / 2;
            Merge(inicio, meio);
            Merge(meio, fim);
            int esquerda = inicio, direita = meio;
            for (int k = inicio; k < fim; k++)
            {
                if (esquerda < meio && (direita >= fim || Comparar(dados[esquerda], dados[direita]) <= 0))
                    auxiliar[k] = dados[esquerda++];
                else
                    auxiliar[k] = dados[direita++];
                movimentos++;
            }
            for (int k = inicio; k < fim; k++) { dados[k] = auxiliar[k]; movimentos++; }
            Registrar(nameof(Merge), $"Intercalação concluída no intervalo [{inicio}, {fim}).");
        }
        void Quick(int inicio, int fim)
        {
            if (inicio >= fim) return;
            int i = inicio, j = fim;
            T pivo = dados[inicio + (fim - inicio) / 2];
            while (i <= j)
            {
                while (Comparar(dados[i], pivo) < 0) i++;
                while (Comparar(dados[j], pivo) > 0) j--;
                if (i <= j) { Trocar(i, j); i++; j--; }
            }
            Registrar(nameof(Quick), $"Partição [{inicio}, {fim}]. Fronteiras finais={j}/{i}.");
            if (inicio < j) Quick(inicio, j);
            if (i < fim) Quick(i, fim);
        }

        switch (algoritmo)
        {
            case AlgoritmoOrdenacao.BubbleSort: Bubble(); break;
            case AlgoritmoOrdenacao.MergeSort: Merge(0, dados.Length); break;
            case AlgoritmoOrdenacao.QuickSort: Quick(0, dados.Length - 1); break;
            default: throw new ArgumentOutOfRangeException(nameof(algoritmo));
        }
        relogio.Stop();
        Registrar(nameof(Ordenar), $"Itens={dados.Length}, comparações={comparacoes}, movimentos={movimentos}.");
        return new(dados, comparacoes, movimentos, relogio.Elapsed);
    }
}
