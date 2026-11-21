using System.Drawing.Drawing2D;

namespace UrnaLogica;

internal sealed class PainelMapa : Control
{
    private readonly Dictionary<Local, PointF> posicoes = new()
    {
        [Local.Central] = new(.14f, .52f),
        [Local.ArquivoNorte] = new(.37f, .52f),
        [Local.UnidadeLeste] = new(.37f, .19f),
        [Local.PostoDeValidacao] = new(.65f, .52f),
        [Local.Cofre] = new(.92f, .48f),
        [Local.ArquivoSul] = new(.26f, .76f),
        [Local.UnidadeOeste] = new(.57f, .76f),
        [Local.CentroDeValidacao] = new(.77f, .52f)
    };

    public Estado EstadoExibido { get; set; } = MapaDasSecoes.Iniciar();
    public HashSet<Local> Visitados { get; } = [];
    public event Action<Local>? LocalEscolhido;

    public PainelMapa()
    {
        DoubleBuffered = true;
        BackColor = Color.FromArgb(242, 245, 249);
        Cursor = Cursors.Hand;
        Dock = DockStyle.Fill;
        AccessibleName = "Mapa das Seções";
    }

    private PointF Centro(Local local)
    {
        PointF posicao = posicoes[local];
        if (EstadoExibido.Cenario == CenarioMapa.Ampliado)
            posicao = local switch
            {
                Local.Central => new(.08f, .48f), Local.ArquivoNorte => new(.28f, .30f),
                Local.UnidadeLeste => new(.51f, .04f), Local.PostoDeValidacao => new(.57f, .37f),
                Local.Cofre => new(.94f, .25f), _ => posicao
            };
        return new(45 + posicao.X * (Width - 100), 35 + posicao.Y * (Height - 110));
    }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);
        foreach (Local local in MapaDasSecoes.Locais(EstadoExibido.Cenario))
        {
            PointF centro = Centro(local);
            if (Math.Pow(e.X - centro.X, 2) + Math.Pow(e.Y - centro.Y, 2) <= 30 * 30)
            {
                LocalEscolhido?.Invoke(local);
                break;
            }
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using var linha = new Pen(Color.FromArgb(160, 174, 192), 3);
        using var bloqueio = new Pen(Color.FromArgb(194, 79, 65), 3) { DashStyle = DashStyle.Dash };
        foreach (Local origem in MapaDasSecoes.Locais(EstadoExibido.Cenario))
        {
            foreach (Local destino in MapaDasSecoes.Vizinhos(origem, EstadoExibido.Cenario))
            {
                if ((int)origem >= (int)destino)
                    continue;
                bool porta = MapaDasSecoes.PassagemAutenticacao(origem, destino);
                bool bloqueada = (porta && !EstadoExibido.PassagemLiberada) ||
                    (destino == Local.UnidadeOeste || origem == Local.UnidadeOeste) && !EstadoExibido.PortaOesteLiberada;
                g.DrawLine(bloqueada ? bloqueio : linha,
                    Centro(origem), Centro(destino));
                if (porta && EstadoExibido.Cenario == CenarioMapa.Prototipo)
                {
                    PointF a = Centro(origem), b = Centro(destino);
                    var area = new RectangleF((a.X + b.X) / 2 - 65, a.Y - 38, 130, 24);
                    TextRenderer.DrawText(g, EstadoExibido.PassagemLiberada ? "LIBERADA" : "BLOQUEADA",
                        Font, Rectangle.Round(area), Color.FromArgb(145, 62, 55),
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                }
            }
        }

        foreach (Local local in MapaDasSecoes.Locais(EstadoExibido.Cenario))
        {
            PointF centro = Centro(local);
            Color cor = local == EstadoExibido.Posicao ? Color.FromArgb(30, 78, 130)
                : Visitados.Contains(local) ? Color.FromArgb(191, 221, 205) : Color.White;
            using var fundo = new SolidBrush(cor);
            g.FillEllipse(fundo, centro.X - 26, centro.Y - 26, 52, 52);
            g.DrawEllipse(linha, centro.X - 26, centro.Y - 26, 52, 52);
            Color texto = local == EstadoExibido.Posicao ? Color.White : Color.FromArgb(34, 47, 62);
            TextRenderer.DrawText(g, ((int)local).ToString(), Font,
                new Rectangle((int)centro.X - 22, (int)centro.Y - 20, 44, 40), texto,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            TextRenderer.DrawText(g, MapaDasSecoes.Nome(local), Font,
                new Rectangle((int)centro.X - 68, (int)centro.Y + 32, 136, 45),
                Color.FromArgb(34, 47, 62), TextFormatFlags.HorizontalCenter | TextFormatFlags.WordBreak);
        }

        TextRenderer.DrawText(g, "Azul · posição exibida     Verde · local explorado ou percorrido\nTracejado · passagem com requisito pendente",
            Font, new Rectangle(18, Height - 60, Width - 36, 54), Color.FromArgb(77, 92, 110),
            TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak);
    }
}
