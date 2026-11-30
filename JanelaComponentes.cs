namespace Baixae;

// Um componente de que o baixae depende.
class Componente
{
    public string Nome { get; }
    public string Descricao { get; }

    Componente(string nome, string descricao)
    {
        Nome = nome;
        Descricao = descricao;
    }

    public static readonly Componente YtDlp  = new("yt-dlp", "faz os downloads");
    public static readonly Componente Ffmpeg = new("ffmpeg", "junta áudio e vídeo e converte para mp3");
    public static readonly Componente Deno   = new("deno",   "necessário para baixar do youtube");
}

// Janela que pede permissao para instalar o que estiver faltando.
class JanelaComponentes : Form
{
    public JanelaComponentes(List<Componente> faltando)
    {
        SuspendLayout();
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;

        int alturaLista = faltando.Count * 26;

        Text = "baixaê";
        ClientSize = new Size(440, 250 + alturaLista);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        BackColor = Visual.Fundo;
        ForeColor = Visual.Branco;

        Controls.Add(new Label
        {
            Text = faltando.Count == 1
                ? "o baixaê precisa de 1 componente"
                : $"o baixaê precisa de {faltando.Count} componentes",
            Font = Visual.Mono(11F, FontStyle.Bold),
            Location = new Point(0, 24),
            Size = new Size(440, 26),
            TextAlign = ContentAlignment.MiddleCenter
        });

        int y = 66;
        foreach (var c in faltando)
        {
            Controls.Add(new Label
            {
                Text = $"• {c.Nome}: {c.Descricao}",
                Font = Visual.Mono(9F),
                ForeColor = Visual.Branco,
                Location = new Point(36, y),
                Size = new Size(380, 22)
            });
            y += 26;
        }

        Controls.Add(new Label
        {
            Text = faltando.Count == 1
                ? "é gratuito, de código aberto e será baixado\ndo site oficial para a pasta do app.\nnada mais no seu computador é alterado."
                : "são gratuitos, de código aberto e serão baixados\ndos sites oficiais para a pasta do app.\nnada mais no seu computador é alterado.",
            Font = Visual.Mono(8.5F),
            ForeColor = Visual.TextoFraco,
            Location = new Point(0, y + 14),
            Size = new Size(440, 60),
            TextAlign = ContentAlignment.MiddleCenter
        });

        var botaoInstalar = new BotaoPilula
        {
            Text = "instalar",
            Destaque = true,
            Location = new Point(36, y + 96),
            Size = new Size(180, 42)
        };
        botaoInstalar.Click += (s, e) => { DialogResult = DialogResult.OK; Close(); };
        Controls.Add(botaoInstalar);

        var botaoAgoraNao = new BotaoPilula
        {
            Text = "agora não",
            Location = new Point(224, y + 96),
            Size = new Size(180, 42)
        };
        botaoAgoraNao.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };
        Controls.Add(botaoAgoraNao);

        ResumeLayout(false);
    }
}
