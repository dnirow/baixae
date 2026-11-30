using System.ComponentModel;
using System.Drawing.Drawing2D;
using System.Drawing.Text;

namespace Baixae;

// Cores, fontes e desenhos usados em todo o app (estilo preto e minimalista).
static class Visual
{
    public static readonly Color Fundo        = Color.Black;
    public static readonly Color Pilula       = Color.FromArgb(28, 28, 30);
    public static readonly Color PilulaHover  = Color.FromArgb(44, 44, 48);
    public static readonly Color Branco       = Color.FromArgb(245, 245, 245);
    public static readonly Color BrancoHover  = Color.FromArgb(220, 220, 220);
    public static readonly Color Borda        = Color.FromArgb(82, 82, 91);
    public static readonly Color TextoFraco   = Color.FromArgb(161, 161, 170);
    public static readonly Color Desativado   = Color.FromArgb(90, 90, 96);
    public static readonly Color Ok           = Color.FromArgb(134, 239, 172);
    public static readonly Color Erro         = Color.FromArgb(248, 113, 113);
    public static readonly Color Aviso        = Color.FromArgb(253, 224, 71);

    // Usa a primeira fonte monoespacada que existir no Windows.
    public static readonly string FonteMono = EscolherFonte("Cascadia Mono", "Cascadia Code", "Consolas", "Courier New");

    static string EscolherFonte(params string[] opcoes)
    {
        using var instaladas = new InstalledFontCollection();
        var nomes = instaladas.Families.Select(f => f.Name).ToHashSet();
        foreach (var nome in opcoes)
            if (nomes.Contains(nome)) return nome;
        return "Courier New";
    }

    public static Font Mono(float tamanho, FontStyle estilo = FontStyle.Regular) => new(FonteMono, tamanho, estilo);

    // Cria um retangulo com cantos arredondados.
    public static GraphicsPath Arredondado(Rectangle r, int raio)
    {
        int d = Math.Min(raio * 2, Math.Min(r.Width, r.Height));
        var p = new GraphicsPath();
        p.AddArc(r.X, r.Y, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }
}

// Um botao em formato de "pilula", desenhado por nos.
// Ele herda de Control (heranca!) e se desenha sozinho no OnPaint.
class BotaoPilula : Control
{
    bool selecionado;
    bool mouseEmCima;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool Destaque { get; set; }   // true = botao principal (branco)

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool Selecionado
    {
        get => selecionado;
        set { selecionado = value; Invalidate(); }
    }

    public BotaoPilula()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        BackColor = Visual.Fundo;
        Cursor = Cursors.Hand;
        Font = Visual.Mono(10F);
    }

    protected override void OnMouseEnter(EventArgs e) { mouseEmCima = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { mouseEmCima = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnTextChanged(EventArgs e) { Invalidate(); base.OnTextChanged(e); }
    protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Parent?.BackColor ?? Visual.Fundo);
        g.SmoothingMode = SmoothingMode.AntiAlias;

        bool claro = Destaque || Selecionado;
        Color fundo = claro
            ? (mouseEmCima && Enabled ? Visual.BrancoHover : Visual.Branco)
            : (mouseEmCima && Enabled ? Visual.PilulaHover : Visual.Pilula);
        Color texto = !Enabled ? Visual.Desativado : (claro ? Color.Black : Visual.Branco);
        if (!Enabled && claro) fundo = Visual.Pilula;

        var r = new Rectangle(0, 0, Width - 1, Height - 1);
        using (var caminho = Visual.Arredondado(r, Height / 2))
        using (var pincel = new SolidBrush(fundo))
            g.FillPath(pincel, caminho);

        TextRenderer.DrawText(g, Text, Font, ClientRectangle, texto,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
    }
}
