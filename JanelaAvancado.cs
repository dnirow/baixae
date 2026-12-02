namespace Baixae;

// Janela de opcoes avancadas: resolucao, formatos e compatibilidade.
class JanelaAvancado : Form
{
    readonly Configuracao config;
    readonly ComboBox listaResolucao;
    readonly ComboBox listaFormatoVideo;
    readonly ComboBox listaFormatoAudio;
    readonly CheckBox caixaCompatibilidade;
    readonly Label dicaAudio;

    // Um item de lista: o valor que o app usa e o texto que a pessoa ve.
    record Opcao(string Valor, string Texto)
    {
        public override string ToString() => Texto;
    }

    public JanelaAvancado(Configuracao config)
    {
        this.config = config;

        SuspendLayout();
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;

        Text = "opções avançadas";
        ClientSize = new Size(440, 410);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        BackColor = Visual.Fundo;
        ForeColor = Visual.Branco;

        Rotulo("opções avançadas", 0, 20, 11F, FontStyle.Bold, Visual.Branco, 440, ContentAlignment.MiddleCenter);

        // ---------- Video ----------
        Rotulo("VÍDEO", 36, 64, 8.5F, FontStyle.Bold, Visual.TextoFraco);

        Rotulo("resolução", 36, 92, 9F, FontStyle.Regular, Visual.Branco);
        listaResolucao = Lista(160, 88, new[]
        {
            new Opcao("", "usar os botões (padrão)"),
            new Opcao("2160", "até 2160p (4K)"),
            new Opcao("1440", "até 1440p"),
            new Opcao("1080", "até 1080p (Full HD)"),
            new Opcao("720", "até 720p (HD)"),
            new Opcao("480", "até 480p"),
            new Opcao("360", "até 360p")
        }, config.Resolucao);

        Rotulo("formato", 36, 132, 9F, FontStyle.Regular, Visual.Branco);
        listaFormatoVideo = Lista(160, 128, new[]
        {
            new Opcao("mp4", "mp4 (padrão)"),
            new Opcao("mkv", "mkv"),
            new Opcao("webm", "webm")
        }, config.FormatoVideo);

        caixaCompatibilidade = new CheckBox
        {
            Text = "máxima compatibilidade (H.264)",
            Checked = config.Compatibilidade,
            Font = Visual.Mono(9F),
            ForeColor = Visual.Branco,
            FlatStyle = FlatStyle.Flat,
            Location = new Point(36, 170),
            AutoSize = true,
            Cursor = Cursors.Hand
        };
        Controls.Add(caixaCompatibilidade);
        Rotulo("abre em qualquer editor, TV ou celular antigo.", 56, 194, 8F, FontStyle.Regular, Visual.TextoFraco);

        // ---------- Audio ----------
        Rotulo("ÁUDIO", 36, 236, 8.5F, FontStyle.Bold, Visual.TextoFraco);

        Rotulo("formato", 36, 264, 9F, FontStyle.Regular, Visual.Branco);
        listaFormatoAudio = Lista(160, 260, new[]
        {
            new Opcao("mp3", "mp3 (padrão)"),
            new Opcao("m4a", "m4a (aac)"),
            new Opcao("opus", "opus"),
            new Opcao("original", "original (sem conversão)"),
            new Opcao("flac", "flac (sem perda)"),
            new Opcao("wav", "wav (sem compressão)")
        }, config.FormatoAudio);

        dicaAudio = Rotulo("", 36, 296, 8F, FontStyle.Regular, Visual.TextoFraco, 368);
        dicaAudio.AutoSize = false;
        dicaAudio.Height = 36;
        listaFormatoAudio.SelectedIndexChanged += (s, e) => AtualizarDicaAudio();
        AtualizarDicaAudio();

        // ---------- Botoes ----------
        var botaoSalvar = new BotaoPilula
        {
            Text = "salvar",
            Destaque = true,
            Location = new Point(36, 346),
            Size = new Size(180, 42)
        };
        botaoSalvar.Click += (s, e) => Salvar();
        Controls.Add(botaoSalvar);

        var botaoCancelar = new BotaoPilula
        {
            Text = "cancelar",
            Location = new Point(224, 346),
            Size = new Size(180, 42)
        };
        botaoCancelar.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };
        Controls.Add(botaoCancelar);

        ResumeLayout(false);
    }

    // Explica o formato de audio escolhido.
    void AtualizarDicaAudio()
    {
        string valor = ((Opcao)listaFormatoAudio.SelectedItem).Valor;
        dicaAudio.Text = valor switch
        {
            "m4a"      => "melhor que o mp3 no mesmo tamanho. ótimo para iPhone.",
            "opus"     => "o mais leve com boa qualidade. nem todo player toca.",
            "original" => "qualidade máxima, sem conversão. o formato depende do site.",
            "flac"     => "sem perda, bom para edição. não melhora o som original e o arquivo fica grande.",
            "wav"      => "sem compressão, para editores. não melhora o som original e o arquivo fica enorme.",
            _          => "toca em qualquer lugar."
        };
    }

    // Guarda as escolhas na configuracao e fecha.
    void Salvar()
    {
        config.Resolucao = ((Opcao)listaResolucao.SelectedItem).Valor;
        config.FormatoVideo = ((Opcao)listaFormatoVideo.SelectedItem).Valor;
        config.Compatibilidade = caixaCompatibilidade.Checked;
        config.FormatoAudio = ((Opcao)listaFormatoAudio.SelectedItem).Valor;
        config.Salvar();

        DialogResult = DialogResult.OK;
        Close();
    }

    // ---------- Pecas da tela ----------
    Label Rotulo(string texto, int x, int y, float tamanho, FontStyle estilo, Color cor,
                 int largura = 0, ContentAlignment alinhamento = ContentAlignment.TopLeft)
    {
        var r = new Label
        {
            Text = texto,
            Font = Visual.Mono(tamanho, estilo),
            ForeColor = cor,
            Location = new Point(x, y),
            TextAlign = alinhamento
        };
        if (largura > 0) { r.AutoSize = false; r.Width = largura; r.Height = 26; }
        else r.AutoSize = true;
        Controls.Add(r);
        return r;
    }

    // Cria uma lista de escolha ja marcando o valor salvo.
    ComboBox Lista(int x, int y, Opcao[] opcoes, string valorAtual)
    {
        var lista = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            FlatStyle = FlatStyle.Flat,
            BackColor = Visual.Pilula,
            ForeColor = Visual.Branco,
            Font = Visual.Mono(9F),
            Location = new Point(x, y),
            Width = 244,
            Cursor = Cursors.Hand
        };
        lista.Items.AddRange(opcoes);

        lista.SelectedIndex = 0;
        for (int i = 0; i < opcoes.Length; i++)
        {
            if (opcoes[i].Valor == (valorAtual ?? "")) lista.SelectedIndex = i;
        }

        Controls.Add(lista);
        return lista;
    }
}
