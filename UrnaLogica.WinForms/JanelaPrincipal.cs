namespace UrnaLogica;

internal sealed partial class JanelaPrincipal : Form
{
    private readonly PainelMapa mapa = new();
    private readonly Label estadoTexto = Texto();
    private readonly Label faseTexto = Texto("Partida manual");
    private readonly Label metricas = Texto();
    private readonly Label eventoAtual = new() { Dock = DockStyle.Fill, Padding = new Padding(8) };
    private readonly ListBox fila = new() { Dock = DockStyle.Fill, HorizontalScrollbar = true };
    private readonly ListView registros = new()
    {
        Dock = DockStyle.Fill, View = View.Details, FullRowSelect = true, GridLines = true, HideSelection = false
    };
    private readonly ComboBox velocidade = Seletor();
    private readonly ComboBox estrategia = Seletor();
    private readonly ComboBox cenario = Seletor();
    private readonly CheckBox tecnica = new() { Text = "Reproduzir exploração técnica", Checked = true, AutoSize = true };
    private readonly Button iniciar = Botao("Iniciar demo");
    private readonly Button pausar = Botao("Pausar");
    private readonly Button passo = Botao("Avançar um passo");
    private readonly Button parar = Botao("Encerrar demo");
    private readonly ComboBox destino = Seletor();
    private readonly Button mover = Botao("Mover");
    private readonly System.Windows.Forms.Timer temporizador = new() { Interval = 500 };
    private readonly ListBox mensagens = new() { Dock = DockStyle.Fill, HorizontalScrollbar = true };
    private readonly SessaoAuditoria sessao;
    private Estado Estado => sessao.EstadoMapa;
    private SequenciaDemo? demo;

    public JanelaPrincipal()
    {
        Text = "Urna Lógica · Auditoria de Verídia";
        Font = new Font("Segoe UI", 10);
        BackColor = Color.White;
        ClientSize = new Size(1320, 920);
        MinimumSize = new Size(1150, 820);
        StartPosition = FormStartPosition.CenterScreen;
        AutoScaleMode = AutoScaleMode.Dpi;
        sessao = new(registro => { if (tecnica.Checked && IsHandleCreated) MostrarRegistro(registro); });
        ConstruirLayout();
        mapa.LocalEscolhido += TentarMover;
        mover.Click += (_, _) => { if (destino.SelectedItem is Local local) TentarMover(local); };
        iniciar.Click += (_, _) => IniciarDemo();
        pausar.Click += (_, _) => AlternarPausa();
        passo.Click += (_, _) => { temporizador.Stop(); Avancar(); AtualizarBotoes(); };
        parar.Click += (_, _) => EncerrarDemo("Demo encerrada. Você pode continuar a partida.");
        temporizador.Tick += (_, _) => Avancar();
        velocidade.SelectedIndexChanged += (_, _) => AplicarVelocidade();
        cenario.SelectedIndexChanged += (_, _) => Reiniciar();
        RegistrarMensagem("Colete autenticação na Unidade Leste e sequência no Arquivo Sul. Chegue ao Cofre.");
        AtualizarEstado();
        AtualizarBotoes();
    }

    private static Label Texto(string texto = "") => new()
    {
        Text = texto, AutoSize = true, MaximumSize = new Size(1000, 0), Margin = new Padding(4, 6, 4, 6)
    };
    private static ComboBox Seletor() => new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 250 };
    private static Button Botao(string texto) => new()
    {
        Text = texto, AutoSize = true, MinimumSize = new Size(110, 34), FlatStyle = FlatStyle.Flat
    };

    private void ConstruirLayout()
    {
        var raiz = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, Padding = new Padding(12) };
        raiz.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        raiz.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
        raiz.RowStyles.Add(new RowStyle(SizeType.Absolute, 180));
        Controls.Add(raiz);
        var abas = new TabControl { Dock = DockStyle.Fill };
        raiz.Controls.Add(abas, 0, 0);
        raiz.Controls.Add(eventoAtual, 0, 1);
        registros.Columns.Add("Classe e método", 245);
        registros.Columns.Add("Técnica", 255);
        registros.Columns.Add("Resultado", 1050);
        registros.SelectedIndexChanged += (_, _) =>
        {
            if (registros.SelectedItems.Count > 0 && registros.SelectedItems[0].Tag is RegistroTecnico registro)
                ExibirRotacao(registro);
        };
        raiz.Controls.Add(registros, 0, 2);
        ConstruirInstrucoes(abas);
        ConstruirArquivo(abas);
        ConstruirTriagem(abas);

        var paginaMapa = new TabPage("3 · Mapa e buscas");
        abas.TabPages.Add(paginaMapa);
        var grade = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 2 };
        grade.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 72));
        grade.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 28));
        grade.RowStyles.Add(new RowStyle(SizeType.Percent, 72));
        grade.RowStyles.Add(new RowStyle(SizeType.Percent, 28));
        paginaMapa.Controls.Add(grade);
        grade.Controls.Add(mapa, 0, 0);
        var jogo = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false,
            AutoScroll = true, Padding = new Padding(8)
        };
        cenario.DataSource = Enum.GetValues<CenarioMapa>();
        cenario.SelectedItem = CenarioMapa.Ampliado;
        estrategia.DataSource = Enum.GetValues<EstrategiaBusca>();
        velocidade.Items.AddRange(["Sem pausa", "Rápida · 100 ms", "Normal · 500 ms", "Lenta · 1500 ms", "Passo a passo"]);
        velocidade.SelectedIndex = 2;
        destino.Format += (_, e) => { if (e.ListItem is Local local) e.Value = MapaDasSecoes.Nome(local); };
        destino.FormattingEnabled = true;
        jogo.Controls.AddRange([faseTexto, estadoTexto, Texto("Cenário"), cenario, Texto("Busca"), estrategia,
            destino, mover, tecnica, velocidade]);
        var comandos = new FlowLayoutPanel { AutoSize = true, MaximumSize = new Size(310, 0) };
        comandos.Controls.AddRange([iniciar, pausar, passo, parar]);
        jogo.Controls.Add(comandos);
        var reiniciar = Botao("Reiniciar mapa");
        reiniciar.Click += (_, _) => Reiniciar();
        jogo.Controls.Add(reiniciar);
        jogo.Controls.Add(metricas);
        grade.Controls.Add(jogo, 1, 0);
        grade.SetRowSpan(jogo, 2);
        var rodape = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2 };
        rodape.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55));
        rodape.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45));
        var grupoMensagens = new GroupBox { Text = "Resultados do jogo", Dock = DockStyle.Fill };
        grupoMensagens.Controls.Add(mensagens);
        var grupoFila = new GroupBox { Text = "Fila da BFS · início → fim", Dock = DockStyle.Fill };
        grupoFila.Controls.Add(fila);
        rodape.Controls.Add(grupoMensagens, 0, 0);
        rodape.Controls.Add(grupoFila, 1, 0);
        grade.Controls.Add(rodape, 0, 1);
        ConstruirCofre(abas);
        ConstruirAuditoria(abas);
        var menu = new MenuStrip();
        var jogarMenu = new ToolStripMenuItem("Jogar");
        var resolverMenu = new ToolStripMenuItem("Resolver");
        var instrucoesMenu = new ToolStripMenuItem("Informações");
        var resultadosMenu = new ToolStripMenuItem("Resultados");
        var sairMenu = new ToolStripMenuItem("Sair");
        jogarMenu.Click += (_, _) => abas.SelectedIndex = 1;
        resolverMenu.Click += (_, _) => 
        {
            abas.SelectedIndex = 3; 
            IniciarDemo(); 
        };
        instrucoesMenu.Click += (_, _) => abas.SelectedIndex = 0;
        resultadosMenu.Click += (_, _) => abas.SelectedIndex = 5;
        sairMenu.Click += (_, _) => Close();
        menu.Items.AddRange([jogarMenu, resolverMenu, instrucoesMenu, resultadosMenu, sairMenu]);
        MainMenuStrip = menu;
        Controls.Add(menu);
    }

    private void MostrarRegistro(RegistroTecnico registro)
    {
        var item = new ListViewItem($"{registro.Classe}.{registro.Metodo}") { Tag = registro };
        item.SubItems.Add(registro.Tecnica);
        item.SubItems.Add(registro.Resultado);
        registros.Items.Add(item);
        if (registros.Items.Count > 2000) registros.Items.RemoveAt(0);
        if (registros.SelectedItems.Count > 0) registros.SelectedItems[0].Selected = false;
        item.Selected = true;
        item.EnsureVisible();
        eventoAtual.Text = $"{registro.Classe}.{registro.Metodo} · {registro.Tecnica}";
        if (registro.ItensFila is { } itens)
        {
            fila.BeginUpdate();
            fila.Items.Clear();
            foreach (string valor in itens) fila.Items.Add(valor);
            fila.EndUpdate();
        }
        if (registro.EstadoAtual is { } explorado)
        {
            mapa.EstadoExibido = explorado;
            mapa.Visitados.Add(explorado.Posicao);
            mapa.Invalidate();
        }
        ExibirRotacao(registro);
    }

    private void TentarMover(Local local)
    {
        if (demo is not null) { RegistrarMensagem("Encerre a demo para retomar as jogadas manuais."); return; }
        Jogada jogada = sessao.Mover(local);
        RegistrarMensagem(jogada.Mensagem);
        if (jogada.Valida) mapa.Visitados.Add(Estado.Posicao);
        AtualizarEstado();
    }

    private void IniciarDemo()
    {
        if (demo is not null) return;
        registros.Items.Clear();
        fila.Items.Clear();
        mapa.Visitados.Clear();
        demo = new(Estado, tecnica.Checked, (EstrategiaBusca)estrategia.SelectedItem!);
        ResultadoBusca resultado = demo.Resultado;
        ultimaBusca = resultado;
        AtualizarArvores(resultado);
        metricas.Text = $"{resultado.Estrategia} · {resultado.OrdemDeVisita.Count} visitados\n" +
            $"Pico fila/profundidade: {resultado.PicoDaFila}\nAVL: altura {resultado.AlturaAvl}, rotações {resultado.RotacoesAvl}\n" +
            $"Busca: {resultado.Tempo.TotalMilliseconds:F3} ms\n" +
            (resultado.Rota is { } rota ? $"Custo da solução: {rota.Count}" : "Sem solução a partir deste estado.");
        RegistrarMensagem("Busca calculada. A coleta técnica está incluída no tempo quando ativada.");
        faseTexto.Text = tecnica.Checked ? $"Demo · exploração gravada {resultado.Estrategia}" : "Demo · execução da solução";
        AplicarVelocidade();
        if (demo.Terminou) FinalizarDemo();
        AtualizarBotoes();
    }

    private void AplicarVelocidade()
    {
        temporizador.Interval = velocidade.SelectedIndex switch { 0 => 1, 1 => 100, 3 => 1500, _ => 500 };
        if (velocidade.SelectedIndex == 4) temporizador.Stop();
        else if (demo is not null) temporizador.Start();
        AtualizarBotoes();
    }
    private void AlternarPausa()
    {
        if (demo is null) return;
        if (temporizador.Enabled) temporizador.Stop();
        else if (velocidade.SelectedIndex != 4) temporizador.Start();
        AtualizarBotoes();
    }
    private void Avancar()
    {
        if (demo is null) return;
        PassoDemo? proximo = demo.Avancar();
        if (proximo?.Registro is { } registro) MostrarRegistro(registro);
        if (proximo?.Destino is { } local)
        {
            faseTexto.Text = "Demo · execução da solução";
            Jogada jogada = sessao.Mover(local);
            if (!jogada.Valida) { EncerrarDemo("Rota interrompida: " + jogada.Mensagem); return; }
            mapa.Visitados.Add(Estado.Posicao);
            RegistrarMensagem($"{MapaDasSecoes.Nome(local)} · {jogada.Mensagem}");
            AtualizarEstado();
        }
        if (demo.Terminou) FinalizarDemo();
    }
    private void FinalizarDemo()
    {
        bool encontrou = demo?.Resultado.Rota is not null;
        EncerrarDemo(encontrou ? "Demonstração concluída." : "Nenhuma rota válida. Estado da partida preservado.");
    }
    private void EncerrarDemo(string mensagem)
    {
        temporizador.Stop();
        demo = null;
        faseTexto.Text = "Partida manual";
        RegistrarMensagem(mensagem);
        AtualizarEstado();
        AtualizarBotoes();
    }
    private void Reiniciar()
    {
        temporizador.Stop();
        demo = null;
        registros.Items.Clear();
        fila.Items.Clear();
        mensagens.Items.Clear();
        mapa.Visitados.Clear();
        ultimaBusca = null;
        finalAvl.Nodes.Clear();
        buscaArvore.Nodes.Clear();
        sessao.ReiniciarMapa((CenarioMapa)cenario.SelectedItem!);
        faseTexto.Text = "Partida manual";
        metricas.Text = "";
        RegistrarMensagem("Mapa reiniciado. Colete as pistas necessárias antes da validação.");
        AtualizarEstado();
        AtualizarBotoes();
    }
    private void AtualizarEstado()
    {
        estadoTexto.Text = $"PARTIDA · {MapaDasSecoes.Nome(Estado.Posicao)}\nEnergia: {Estado.Energia}\n" +
            $"Autenticação: {Estado.TemPista}\nSequência: {Estado.TemSequencia}\n" +
            (sessao.MapaConcluido ? "COFRE ALCANÇADO" : "Chegue ao Cofre com as pistas.");
        mapa.EstadoExibido = Estado;
        mapa.Invalidate();
        destino.DataSource = MapaDasSecoes.Vizinhos(Estado.Posicao, Estado.Cenario).ToArray();
        AtualizarProgresso();
    }
    private void AtualizarBotoes()
    {
        bool ativa = demo is not null;
        iniciar.Enabled = !ativa && !sessao.MapaConcluido;
        pausar.Enabled = ativa && velocidade.SelectedIndex != 4;
        pausar.Text = temporizador.Enabled ? "Pausar" : "Continuar";
        passo.Enabled = ativa;
        parar.Enabled = ativa;
        mover.Enabled = !ativa && !sessao.MapaConcluido;
        destino.Enabled = mover.Enabled;
        tecnica.Enabled = !ativa;
        estrategia.Enabled = !ativa;
    }
    private void RegistrarMensagem(string texto)
    {
        mensagens.Items.Add(texto);
        mensagens.TopIndex = mensagens.Items.Count - 1;
    }
    protected override void Dispose(bool disposing)
    {
        if (disposing) temporizador.Dispose();
        base.Dispose(disposing);
    }
}
