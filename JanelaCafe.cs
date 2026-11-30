namespace Baixae;

// Janelinha do "me paga um cafe", com a chave Pix aleatoria.
class JanelaCafe : Form
{
    const string ChavePix = "314a7f49-7234-46b8-9d50-d700bfeae451";

    public JanelaCafe()
    {
        SuspendLayout();
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;

        Text = "me paga um café";
        ClientSize = new Size(420, 268);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        BackColor = Visual.Fundo;
        ForeColor = Visual.Branco;

        Controls.Add(new Label
        {
            Text = "☕",
            Font = new Font("Segoe UI Emoji", 22F),
            Location = new Point(0, 16),
            Size = new Size(420, 46),
            TextAlign = ContentAlignment.MiddleCenter
        });

        Controls.Add(new Label
        {
            Text = "o baixaê é e sempre será gratuito.\nse ele te ajudou e você quiser apoiar\ncom qualquer valor, obrigado!",
            Font = Visual.Mono(9.5F),
            ForeColor = Visual.Branco,
            Location = new Point(0, 66),
            Size = new Size(420, 60),
            TextAlign = ContentAlignment.MiddleCenter
        });

        Controls.Add(new Label
        {
            Text = "chave pix (aleatória)",
            Font = Visual.Mono(8.5F),
            ForeColor = Visual.TextoFraco,
            Location = new Point(0, 136),
            Size = new Size(420, 18),
            TextAlign = ContentAlignment.MiddleCenter
        });

        var campoChave = new TextBox
        {
            Text = ChavePix,
            ReadOnly = true,
            Font = Visual.Mono(9F),
            BackColor = Visual.Pilula,
            ForeColor = Visual.Branco,
            BorderStyle = BorderStyle.None,
            TextAlign = HorizontalAlignment.Center,
            Location = new Point(30, 162),
            Width = 360
        };
        Controls.Add(campoChave);

        var botaoCopiar = new BotaoPilula
        {
            Text = "copiar chave",
            Destaque = true,
            Location = new Point(30, 206),
            Size = new Size(176, 40)
        };
        botaoCopiar.Click += (s, e) =>
        {
            Clipboard.SetText(ChavePix);
            botaoCopiar.Text = "copiada ✓";
        };
        Controls.Add(botaoCopiar);

        var botaoFechar = new BotaoPilula
        {
            Text = "fechar",
            Location = new Point(214, 206),
            Size = new Size(176, 40)
        };
        botaoFechar.Click += (s, e) => Close();
        Controls.Add(botaoFechar);

        ResumeLayout(false);
    }
}
