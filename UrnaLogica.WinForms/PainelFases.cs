using System.Text;
using System.Text.Json;

namespace UrnaLogica;

internal sealed partial class JanelaPrincipal
{
    private readonly DataGridView gradeArquivo = Grade();
    private readonly Label resultadoArquivo = Texto();
    private readonly Label estadoTriagem = Texto();
    private readonly Label progresso = Texto();
    private readonly TreeView antesAvl = new() { Dock = DockStyle.Fill };
    private readonly TreeView depoisAvl = new() { Dock = DockStyle.Fill };
    private readonly TreeView finalAvl = new() { Dock = DockStyle.Fill };
    private readonly TreeView buscaArvore = new() { Dock = DockStyle.Fill };
    private readonly Label estadoCofre = Texto("Escolha se os dois estados abaixo são equivalentes.");
    private readonly DataGridView gradeAuditoria = Grade();
    private readonly DataGridView gradeBuscas = Grade();
    private readonly DataGridView gradeOrdenacoes = Grade();
    private readonly Label resultadoAuditoria = Texto("Conclua as quatro etapas e execute a auditoria.");
    private ResultadoBusca? ultimaBusca;
    private RelatorioAuditoria? ultimoRelatorio;
    private IReadOnlyList<MedicaoBusca> medicoesBuscas = [];
    private IReadOnlyList<MedicaoOrdenacao> medicoesOrdenacoes = [];

    private static DataGridView Grade() => new()
    {
        Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false,
        AllowUserToDeleteRows = false, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.DisplayedCells,
        BackgroundColor = Color.White, RowHeadersVisible = false, SelectionMode = DataGridViewSelectionMode.FullRowSelect
    };

    private static TableLayoutPanel Pagina(TabControl abas, string nome)
    {
        var pagina = new TabPage(nome);
        abas.TabPages.Add(pagina);
        var grade = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 3, ColumnCount = 1, Padding = new Padding(10) };
        grade.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        grade.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        grade.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        pagina.Controls.Add(grade);
        return grade;
    }

    private static FlowLayoutPanel Barra() => new()
    {
        Dock = DockStyle.Top, AutoSize = true, WrapContents = true, Padding = new Padding(4)
    };

    private void ConstruirArquivo(TabControl abas)
    {
        var pagina = Pagina(abas, "1 · Arquivo");
        var topo = new FlowLayoutPanel
        {
            Dock = DockStyle.Top, AutoSize = true, FlowDirection = FlowDirection.TopDown, WrapContents = false
        };
        topo.Controls.Add(Texto("Ordene o lote por zona, seção e horário para obter o primeiro selo. IDs são únicos."));
        var barra = Barra();
        var quantidade = new NumericUpDown { Minimum = 6, Maximum = 2000, Value = 30, Width = 80 };
        var seed = new NumericUpDown { Minimum = 0, Maximum = int.MaxValue, Value = 2042, Width = 100 };
        var algoritmo = Seletor();
        algoritmo.DataSource = Enum.GetValues<AlgoritmoOrdenacao>();
        var criterio = Seletor();
        criterio.DataSource = Enum.GetValues<CriterioRegistro>();
        var gerar = Botao("Gerar / embaralhar");
        var ordenar = Botao("Ordenar");
        barra.Controls.AddRange([Texto("Registros"), quantidade, Texto("Seed"), seed, gerar,
            algoritmo, criterio, ordenar]);
        topo.Controls.Add(barra);
        pagina.Controls.Add(topo, 0, 0);
        pagina.Controls.Add(gradeArquivo, 0, 1);
        pagina.Controls.Add(resultadoArquivo, 0, 2);

        gerar.Click += (_, _) =>
        {
            sessao.GerarArquivo((int)quantidade.Value, (int)seed.Value);
            AtualizarArquivo();
            AtualizarTriagem();
            AtualizarProgresso();
            resultadoArquivo.Text = $"Lote embaralhado. Seed={sessao.Seed}. A geração reinicia a triagem.";
        };
        ordenar.Click += (_, _) =>
        {
            ResultadoOrdenacao<Registro> resultado = sessao.OrdenarArquivo((AlgoritmoOrdenacao)algoritmo.SelectedItem!,
                (CriterioRegistro)criterio.SelectedItem!);
            AtualizarArquivo();
            AtualizarTriagem();
            resultadoArquivo.Text = $"{(sessao.ArquivoValido ? "SELO DO ARQUIVO OBTIDO." : "Revise o critério de ordenação.")} " +
                $"A triagem foi reiniciada. Comparações={resultado.Comparacoes}; movimentos={resultado.Movimentacoes}; tempo={resultado.Tempo.TotalMilliseconds:F3} ms.";
            AtualizarProgresso();
        };
        AtualizarArquivo();
    }

    private void AtualizarArquivo() => gradeArquivo.DataSource = sessao.Registros.Select(r =>
        new { r.Id, r.Zona, r.Secao, r.Opcao, Horario = r.Hora, r.Status }).ToArray();

    private void ConstruirTriagem(TabControl abas)
    {
        var pagina = Pagina(abas, "2 · Triagem");
        var barra = Barra();
        var guardar = Botao("Fila → Reserva");
        var aceitarFila = Botao("Fila → Trilha");
        var aceitarReserva = Botao("Reserva → Trilha");
        var descartar = Botao("Fila → Descarte");
        var retirar = Botao("Trilha → Reserva");
        var desfazer = Botao("Desfazer");
        var reiniciar = Botao("Reiniciar triagem");
        barra.Controls.AddRange([guardar, aceitarFila, aceitarReserva, retirar, descartar, desfazer, reiniciar]);
        pagina.Controls.Add(barra, 0, 0);
        var conteudo = new Panel { Dock = DockStyle.Fill, AutoScroll = true, Padding = new Padding(18) };
        estadoTriagem.Font = new Font("Segoe UI", 13);
        conteudo.Controls.Add(estadoTriagem);
        pagina.Controls.Add(conteudo, 0, 1);
        pagina.Controls.Add(Texto("Aceite apenas a próxima evidência exigida. E3 e E5 devem ir ao descarte. " +
            "A reserva usa LIFO. Desfazer restaura a última ação válida e todas as posições."), 0, 2);

        void Acionar(AcaoTriagem acao)
        {
            RespostaAcao resultado = sessao.Triagem.Executar(acao);
            AtualizarTriagem();
            RegistrarMensagem(resultado.Mensagem);
            estadoTriagem.Text += "\n\n" + resultado.Mensagem;
            AtualizarProgresso();
        }
        guardar.Click += (_, _) => Acionar(AcaoTriagem.GuardarNaReserva);
        aceitarFila.Click += (_, _) => Acionar(AcaoTriagem.AceitarDaFila);
        aceitarReserva.Click += (_, _) => Acionar(AcaoTriagem.AceitarDaReserva);
        descartar.Click += (_, _) => Acionar(AcaoTriagem.DescartarDaFila);
        retirar.Click += (_, _) => Acionar(AcaoTriagem.RetirarUltimaDaTrilha);
        desfazer.Click += (_, _) =>
        {
            RespostaAcao resposta = sessao.Triagem.Desfazer();
            AtualizarTriagem();
            estadoTriagem.Text += "\n\n" + resposta.Mensagem;
            AtualizarProgresso();
        };
        reiniciar.Click += (_, _) => { sessao.Triagem.Reiniciar(); AtualizarTriagem(); AtualizarProgresso(); };
        AtualizarTriagem();
    }

    private void AtualizarTriagem()
    {
        EstadoTriagem s = sessao.Triagem.Fotografar();
        static string Itens(string[] itens) => itens.Length == 0 ? "(vazia)" : string.Join(" → ", itens);
        string referencias = string.Join("\n", sessao.Registros.Take(6).Select((r, i) => $"E{i + 1} = {r.Id}"));
        estadoTriagem.Text = $"OBJETIVO · {string.Join(" → ", sessao.Triagem.Alvo)}\n\n" +
            $"FILA · início → fim\n{Itens(s.Entrada)}\n\n" +
            $"RESERVA · topo → base\n{Itens(s.Reserva)}\n\n" +
            $"LISTA DE CUSTÓDIA\n{Itens(s.Trilha)}\n\n" +
            $"DESCARTE\n{Itens(s.Descartadas)}\n\n" +
            $"Ações que podem ser desfeitas: {sessao.Triagem.AcoesDesfaziveis}\n" +
            (sessao.Triagem.Concluida ? "SELO DA TRIAGEM OBTIDO\n" : "") +
            "\nREFERÊNCIAS AO LOTE ATUAL\n" + referencias;
    }

    private void ConstruirCofre(TabControl abas)
    {
        var pagina = Pagina(abas, "4 · Cofre / AVL");
        var topo = new FlowLayoutPanel
        {
            Dock = DockStyle.Top, FlowDirection = FlowDirection.TopDown, AutoSize = true, WrapContents = false
        };
        topo.Controls.Add(Texto("Dois estados no Arquivo Norte têm a mesma energia. Um possui autenticação e a passagem liberada. " +
            "O outro possui ambas pendentes. Eles são equivalentes?"));
        var barra = Barra();
        var iguais = Botao("São equivalentes");
        var distintos = Botao("São distintos");
        var reiniciar = Botao("Reiniciar cofre");
        var busca = Botao("Inspecionar última busca");
        barra.Controls.AddRange([iguais, distintos, reiniciar, busca]);
        topo.Controls.Add(barra);
        topo.Controls.Add(estadoCofre);
        pagina.Controls.Add(topo, 0, 0);
        var arvores = new TabControl { Dock = DockStyle.Fill };
        void Adicionar(string nome, Control controle)
        {
            var aba = new TabPage(nome);
            aba.Controls.Add(controle);
            arvores.TabPages.Add(aba);
        }
        Adicionar("AVL antes da rotação", antesAvl);
        Adicionar("AVL depois da rotação", depoisAvl);
        Adicionar("AVL final da busca", finalAvl);
        Adicionar("Árvore de exploração", buscaArvore);
        pagina.Controls.Add(arvores, 0, 1);
        pagina.Controls.Add(Texto("Selecione uma rotação no painel técnico para inspecionar o antes e depois. " +
            "Nos nós, h representa altura e FB representa fator de balanceamento."), 0, 2);
        void Responder(bool equivalentes)
        {
            RespostaAcao resposta = sessao.ResolverEnigmaCofre(equivalentes);
            estadoCofre.Text = resposta.Mensagem;
            AtualizarProgresso();
        }
        iguais.Click += (_, _) => Responder(true);
        distintos.Click += (_, _) => Responder(false);
        reiniciar.Click += (_, _) =>
        {
            sessao.ReiniciarCofre();
            antesAvl.Nodes.Clear();
            depoisAvl.Nodes.Clear();
            estadoCofre.Text = "Cofre reiniciado. Compare os dois estados.";
            AtualizarProgresso();
        };
        busca.Click += (_, _) =>
        {
            if (ultimaBusca is null) estadoCofre.Text = "Execute uma busca no mapa para gerar as árvores.";
            else AtualizarArvores(ultimaBusca);
        };
    }

    private static void DesenharAvl(TreeView destinoArvore, RetratoAvl? retrato)
    {
        destinoArvore.BeginUpdate();
        destinoArvore.Nodes.Clear();
        TreeNode No(RetratoAvl no, string lado)
        {
            var visual = new TreeNode($"{lado}{no.Chave} · h={no.Altura}, FB={no.Fator}");
            if (no.Esquerda is { } esquerda) visual.Nodes.Add(No(esquerda, "E · "));
            if (no.Direita is { } direita) visual.Nodes.Add(No(direita, "D · "));
            return visual;
        }
        if (retrato is not null)
        {
            destinoArvore.Nodes.Add(No(retrato, ""));
            destinoArvore.Nodes[0].Expand();
        }
        destinoArvore.EndUpdate();
    }

    private void ExibirRotacao(RegistroTecnico registro)
    {
        if (registro.ArvoreAntes is not null) DesenharAvl(antesAvl, registro.ArvoreAntes);
        if (registro.ArvoreDepois is not null) DesenharAvl(depoisAvl, registro.ArvoreDepois);
    }

    private void AtualizarArvores(ResultadoBusca resultado)
    {
        DesenharAvl(finalAvl, resultado.Arvore);
        buscaArvore.BeginUpdate();
        buscaArvore.Nodes.Clear();
        if (resultado.OrdemDeVisita.Count > 0)
        {
            Estado inicio = resultado.OrdemDeVisita[0];
            var raiz = new TreeNode(inicio.ToString());
            buscaArvore.Nodes.Add(raiz);
            var nos = new Dictionary<Estado, TreeNode> { [inicio] = raiz };
            foreach (LigacaoBusca ligacao in resultado.Exploracao)
            {
                var no = new TreeNode(ligacao.Destino.ToString());
                nos[ligacao.Origem].Nodes.Add(no);
                nos[ligacao.Destino] = no;
            }
            raiz.Expand();
        }
        buscaArvore.EndUpdate();
    }

    private void ConstruirAuditoria(TabControl abas)
    {
        var pagina = Pagina(abas, "5 · Auditoria final");
        var topo = new FlowLayoutPanel
        {
            Dock = DockStyle.Top, FlowDirection = FlowDirection.TopDown, AutoSize = true, WrapContents = false
        };
        var barra = Barra();
        var auditar = Botao("Auditar partida");
        var comparar = Botao("Comparar algoritmos");
        var exportar = Botao("Exportar evidências");
        barra.Controls.AddRange([auditar, comparar, exportar]);
        topo.Controls.Add(progresso);
        topo.Controls.Add(barra);
        topo.Controls.Add(resultadoAuditoria);
        pagina.Controls.Add(topo, 0, 0);
        var tabelas = new TabControl { Dock = DockStyle.Fill };
        foreach ((string nome, DataGridView grade) in new[] { ("Consistência", gradeAuditoria), ("BFS × DFS", gradeBuscas),
            ("Ordenações", gradeOrdenacoes) })
        {
            var aba = new TabPage(nome);
            aba.Controls.Add(grade);
            tabelas.TabPages.Add(aba);
        }
        pagina.Controls.Add(tabelas, 0, 1);
        pagina.Controls.Add(Texto("Comparações usam três repetições, dois cenários de busca e tamanhos 20/100/500 para ordenação. " +
            "BFS minimiza movimentos com custo unitário. DFS pode encontrar uma rota mais longa. Pico representa fila na BFS e profundidade na DFS."), 0, 2);
        auditar.Click += (_, _) =>
        {
            if (demo is not null) { resultadoAuditoria.Text = "Encerre a demo antes de auditar a partida."; return; }
            ultimoRelatorio = sessao.Auditar();
            gradeAuditoria.DataSource = ultimoRelatorio.Evidencias.ToArray();
            resultadoAuditoria.Text = ultimoRelatorio.Consistente
                ? "AUDITORIA CONSISTENTE · cinco selos obtidos. Resultados ordenados por Merge Sort."
                : "AUDITORIA PENDENTE · confira os itens marcados como falsos.";
        };
        comparar.Click += (_, _) =>
        {
            medicoesBuscas = Experimentos.CompararBuscas();
            medicoesOrdenacoes = Experimentos.CompararOrdenacoes(sessao.Seed);
            gradeBuscas.DataSource = medicoesBuscas.ToArray();
            gradeOrdenacoes.DataSource = medicoesOrdenacoes.ToArray();
            resultadoAuditoria.Text = "Comparação concluída. " + Experimentos.Ambiente;
        };
        exportar.Click += (_, _) => ExportarEvidencias();
        AtualizarProgresso();
    }

    private void AtualizarProgresso()
    {
        int selos = new[] { sessao.ArquivoValido, sessao.Triagem.Concluida, sessao.MapaConcluido, sessao.CofreValidado }.Count(v => v);
        progresso.Text = $"Selos das etapas: {selos}/4 · Arquivo={sessao.ArquivoValido} · Triagem={sessao.Triagem.Concluida} · " +
            $"Mapa={sessao.MapaConcluido} · Cofre={sessao.CofreValidado}. O quinto selo é concedido pela auditoria.";
        ultimoRelatorio = null;
        gradeAuditoria.DataSource = null;
        resultadoAuditoria.Text = "Execute a auditoria para verificar o estado atual da partida.";
    }

    private void ExportarEvidencias()
    {
        using var dialogo = new SaveFileDialog { Filter = "JSON|*.json", FileName = "UrnaLogica_Evidencias.json" };
        if (dialogo.ShowDialog(this) != DialogResult.OK) return;
        // Recalcular impede exportar um parecer antigo após alterações.
        RelatorioAuditoria relatorio = sessao.Auditar();
        var evidencia = new
        {
            GeradoEm = DateTimeOffset.Now, Ambiente = Experimentos.Ambiente, sessao.Seed,
            Estado = sessao.EstadoMapa.ToString(), Relatorio = relatorio.Evidencias,
            relatorio.Consistente, Buscas = medicoesBuscas, Ordenacoes = medicoesOrdenacoes,
            UsoIag = "Consulte REGISTRO_IAG.md. Campos de validação humana devem ser preenchidos pelo autor."
        };
        try
        {
            File.WriteAllText(dialogo.FileName, JsonSerializer.Serialize(evidencia,
                new JsonSerializerOptions { WriteIndented = true }), Encoding.UTF8);
            resultadoAuditoria.Text = "Evidências exportadas com a auditoria recalculada.";
        }
        catch (IOException erro) { MessageBox.Show(this, erro.Message, "Falha ao salvar"); }
        catch (UnauthorizedAccessException erro) { MessageBox.Show(this, erro.Message, "Sem permissão de gravação"); }
    }

    private static void ConstruirInstrucoes(TabControl abas)
    {
        var pagina = new TabPage("Informações");
        abas.TabPages.Add(pagina);
        pagina.Controls.Add(new TextBox
        {
            Dock = DockStyle.Fill, Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical,
            Font = new Font("Segoe UI", 12), Text =
                "Aluno: Jayro Duque\r\n" +
                "Curso: Mestrado Profissional em Computação Aplicada\r\n" +
                "Disciplina: Estruturas de Dados e Análise de Algoritmos\r\n\r\n\r\n\r\n" +
                "VERÍDIA · 2042\r\n\r\n" +
                "Você é um Analista de Integridade. Recupere quatro selos e peça a auditoria final para obter o quinto.\r\n\r\n" +
                "1. Ordene o lote por zona, seção e horário. Experimente os três algoritmos.\r\n\r\n" +
                "2. Monte E2 → E4 → E1 → E6. A fila é FIFO, a reserva é LIFO e a trilha é uma lista ligada. " +
                "Apenas E3 e E5 podem ser descartadas. Você pode desfazer ações.\r\n\r\n" +
                "3. No cenário ampliado, colete autenticação na Unidade Leste e sequência no Arquivo Sul. " +
                "A Unidade Oeste exige sequência. Centro de Validação e Cofre exigem ambas. Cada movimento custa uma unidade.\r\n\r\n" +
                "4. Compare os estados e observe a rotação AVL. A BFS e a DFS também usam AVL para impedir repetição de estados.\r\n\r\n" +
                "5. Audite a partida e compare os algoritmos. A demo resolve o mapa a partir do estado atual. " +
                "Você pode pausar, avançar e escolher a velocidade.\r\n\r\n" +
                "O painel técnico registra classe, método, conceito e resultado. Durante a exploração gravada, " +
                "o mapa destaca o estado explorado. O painel PARTIDA mostra o estado real do jogador.\r\n\r\n" +
                "O cenário pequeno tem cinco locais e cinco unidades de energia. O ampliado tem oito locais, " +
                "onze conexões e doze unidades. Dados e personagens são inteiramente fictícios."
        });
    }
}
