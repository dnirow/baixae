using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace BaixadorSimples;

// A classe JanelaPrincipal e o "molde" da nossa janela.
// Ela herda de Form, a classe de janela pronta do Windows Forms (heranca!).
public class JanelaPrincipal : Form
{
    // ---------- Cores ----------
    static readonly Color CorFundo      = Color.FromArgb(24, 24, 37);
    static readonly Color CorCampo      = Color.FromArgb(49, 50, 68);
    static readonly Color CorBotao      = Color.FromArgb(58, 60, 82);
    static readonly Color CorDestaque   = Color.FromArgb(59, 130, 246);
    static readonly Color CorTexto      = Color.FromArgb(205, 214, 244);
    static readonly Color CorTextoFraco = Color.FromArgb(147, 153, 178);
    static readonly Color CorOk         = Color.FromArgb(166, 227, 161);
    static readonly Color CorErro       = Color.FromArgb(243, 139, 168);
    static readonly Color CorAviso      = Color.FromArgb(249, 226, 175);

    // ---------- Caminhos ----------
    // O yt-dlp fica guardado na pasta do usuario (AppData\Local\BaixadorSimples).
    readonly string pastaApp = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "BaixadorSimples");

    // Os arquivos baixados vao para Downloads\Baixador Simples.
    readonly string pastaDownloads = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads", "Baixador Simples");

    string CaminhoYtDlp => Path.Combine(pastaApp, "yt-dlp.exe");

    const string UrlYtDlp = "https://github.com/yt-dlp/yt-dlp/releases/latest/download/yt-dlp.exe";

    // ---------- Estado (as escolhas do usuario) ----------
    string tipo = "video";       // "video" ou "audio"
    string qualidade = "alta";   // "alta", "media" ou "baixa"
    bool temFfmpeg;
    bool temDeno;
    Process processo;            // o yt-dlp rodando no momento (null = nada rodando)
    volatile string ultimoErro;

    // ---------- Controles da tela ----------
    TextBox campoLink;
    Button botaoBaixar;
    Label rotuloDica;
    Label rotuloStatus;
    Panel trilhoProgresso;
    Panel barraProgresso;
    LinkLabel linkAtualizar;
    readonly List<Button> botoesTipo = new();
    readonly List<Button> botoesQualidade = new();

    static readonly Regex RegexProgresso   = new(@"\[download\]\s+(\d+(?:\.\d+)?)%");
    static readonly Regex RegexVelocidade  = new(@"at\s+(\S+/s)");

    public JanelaPrincipal()
    {
        SuspendLayout();
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;

        Text = "Baixador Simples";
        ClientSize = new Size(520, 482);
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        BackColor = CorFundo;
        ForeColor = CorTexto;
        Font = new Font("Segoe UI", 10F);

        MontarTela();
        ResumeLayout(false);

        // Quando a janela aparecer, prepara tudo (verifica dependencias, baixa o yt-dlp se precisar).
        Shown += async (s, e) => await PrepararAsync();

        // Se fechar a janela no meio de um download, encerra o yt-dlp.
        FormClosing += (s, e) =>
        {
            try { if (processo != null && !processo.HasExited) processo.Kill(true); } catch { }
        };
    }

    // =====================================================================
    //  MONTAGEM DA TELA (o "frontend")
    // =====================================================================
    void MontarTela()
    {
        Rotulo("Baixador Simples", 28, 18, 20F, FontStyle.Bold, Color.White);
        Rotulo("Cole o link, escolha o formato e a qualidade.", 31, 60, 9.5F, FontStyle.Regular, CorTextoFraco);

        // Link
        Rotulo("LINK", 31, 98, 8.5F, FontStyle.Bold, CorTextoFraco);
        campoLink = new TextBox
        {
            Location = new Point(30, 120),
            Size = new Size(370, 30),
            Font = new Font("Segoe UI", 11F),
            BackColor = CorCampo,
            ForeColor = Color.White,
            BorderStyle = BorderStyle.FixedSingle,
            PlaceholderText = "https://www.youtube.com/watch?v=..."
        };
        Controls.Add(campoLink);
                var botaoColar = new Button
        {
            Text = "Colar",
            Location = new Point(410, 120),
            Size = new Size(80, 29),
            FlatStyle = FlatStyle.Flat,
            BackColor = CorBotao,
            ForeColor = Color.White,
            Cursor = Cursors.Hand
        };
        botaoColar.FlatAppearance.BorderSize = 0;
        botaoColar.Click += (s, e) => campoLink.Text = Clipboard.GetText();
        Controls.Add(botaoColar);   

        // Formato
        Rotulo("FORMATO", 31, 162, 8.5F, FontStyle.Bold, CorTextoFraco);
        botoesTipo.Add(BotaoOpcao("Vídeo", "video", 30, 184, 226, valor => tipo = valor));
        botoesTipo.Add(BotaoOpcao("Áudio (MP3)", "audio", 264, 184, 226, valor => tipo = valor));

        // Qualidade
        Rotulo("QUALIDADE", 31, 236, 8.5F, FontStyle.Bold, CorTextoFraco);
        botoesQualidade.Add(BotaoOpcao("Alta", "alta", 30, 258, 148, valor => qualidade = valor));
        botoesQualidade.Add(BotaoOpcao("Média", "media", 186, 258, 148, valor => qualidade = valor));
        botoesQualidade.Add(BotaoOpcao("Baixa", "baixa", 342, 258, 148, valor => qualidade = valor));

        rotuloDica = Rotulo("", 31, 302, 9F, FontStyle.Regular, CorTextoFraco);

        // Botao principal
        botaoBaixar = new Button
        {
            Text = "Baixar",
            Location = new Point(30, 334),
            Size = new Size(460, 46),
            FlatStyle = FlatStyle.Flat,
            BackColor = CorDestaque,
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 11F, FontStyle.Bold),
            Cursor = Cursors.Hand
        };
        botaoBaixar.FlatAppearance.BorderSize = 0;
        botaoBaixar.FlatAppearance.MouseOverBackColor = Clarear(CorDestaque, 18);
        botaoBaixar.FlatAppearance.MouseDownBackColor = Clarear(CorDestaque, 30);
        botaoBaixar.Click += async (s, e) => await BaixarAsync();
        Controls.Add(botaoBaixar);
        AcceptButton = botaoBaixar; // Enter no campo de link = clicar em Baixar

        // Barra de progresso feita com dois paineis (trilho + preenchimento)
        trilhoProgresso = new Panel { Location = new Point(30, 396), Size = new Size(460, 6), BackColor = CorCampo };
        barraProgresso = new Panel { Location = new Point(0, 0), Size = new Size(0, 6), BackColor = CorDestaque };
        trilhoProgresso.Controls.Add(barraProgresso);
        Controls.Add(trilhoProgresso);

        rotuloStatus = new Label
        {
            Location = new Point(30, 410),
            Size = new Size(460, 36),
            Font = new Font("Segoe UI", 9F),
            ForeColor = CorTextoFraco
        };
        Controls.Add(rotuloStatus);

        // Rodape
        var linkPasta = Link("Abrir pasta de downloads", 30, 452);
        linkPasta.LinkClicked += (s, e) =>
        {
            Directory.CreateDirectory(pastaDownloads);
            Process.Start("explorer.exe", pastaDownloads);
        };

        linkAtualizar = Link("Atualizar yt-dlp", 0, 452);
        linkAtualizar.Left = 490 - linkAtualizar.PreferredWidth;
        linkAtualizar.LinkClicked += async (s, e) =>
            await RodarYtDlpAsync(new List<string> { "-U" }, "Atualizando o yt-dlp...", "yt-dlp atualizado.");

        AtualizarSelecao();
    }

    Label Rotulo(string texto, int x, int y, float tamanho, FontStyle estilo, Color cor)
    {
        var r = new Label
        {
            Text = texto,
            Location = new Point(x, y),
            AutoSize = true,
            Font = new Font("Segoe UI", tamanho, estilo),
            ForeColor = cor
        };
        Controls.Add(r);
        return r;
    }

    LinkLabel Link(string texto, int x, int y)
    {
        var l = new LinkLabel
        {
            Text = texto,
            Location = new Point(x, y),
            AutoSize = true,
            Font = new Font("Segoe UI", 9F),
            LinkColor = CorTextoFraco,
            ActiveLinkColor = CorTexto,
            DisabledLinkColor = CorCampo,
            LinkBehavior = LinkBehavior.HoverUnderline
        };
        Controls.Add(l);
        return l;
    }

    // Cria um botao de opcao (tipo "liga/desliga" em grupo).
    Button BotaoOpcao(string texto, string valor, int x, int y, int largura, Action<string> aoEscolher)
    {
        var b = new Button
        {
            Text = texto,
            Tag = valor,
            Location = new Point(x, y),
            Size = new Size(largura, 38),
            FlatStyle = FlatStyle.Flat,
            ForeColor = Color.White,
            Cursor = Cursors.Hand
        };
        b.FlatAppearance.BorderSize = 0;
        b.Click += (s, e) =>
        {
            aoEscolher(valor);
            AtualizarSelecao();
        };
        Controls.Add(b);
        return b;
    }

    // Pinta de roxo o botao escolhido e atualiza a dica de qualidade.
    void AtualizarSelecao()
    {
        foreach (var b in botoesTipo) Pintar(b, (string)b.Tag == tipo);
        foreach (var b in botoesQualidade) Pintar(b, (string)b.Tag == qualidade);

        rotuloDica.Text = (tipo, qualidade) switch
        {
            ("video", "alta")  => "Melhor qualidade disponível (arquivo maior).",
            ("video", "media") => "Até 720p: equilíbrio entre qualidade e tamanho.",
            ("video", "baixa") => "Menor qualidade disponível (arquivo menor).",
            ("audio", "alta")  => "MP3 em alta qualidade (cerca de 245 kbps).",
            ("audio", "media") => "MP3 em qualidade média (cerca de 130 kbps).",
            _                  => "MP3 leve (cerca de 65 kbps)."
        };
    }

    void Pintar(Button b, bool selecionado)
    {
        var cor = selecionado ? CorDestaque : CorBotao;
        b.BackColor = cor;
        b.FlatAppearance.MouseOverBackColor = Clarear(cor, 18);
        b.FlatAppearance.MouseDownBackColor = Clarear(cor, 30);
        b.Font = new Font("Segoe UI", 10F, selecionado ? FontStyle.Bold : FontStyle.Regular);
    }

    static Color Clarear(Color c, int quanto) => Color.FromArgb(
        Math.Min(255, c.R + quanto), Math.Min(255, c.G + quanto), Math.Min(255, c.B + quanto));

    void Status(string texto, Color cor)
    {
        rotuloStatus.Text = texto;
        rotuloStatus.ForeColor = cor;
    }

    void DefinirProgresso(double porcentagem)
    {
        porcentagem = Math.Clamp(porcentagem, 0, 100);
        barraProgresso.Width = (int)(trilhoProgresso.Width * porcentagem / 100);
    }

    void BloquearTela(bool ocupado)
    {
        botaoBaixar.Enabled = !ocupado;
        botaoBaixar.Text = ocupado ? "Aguarde..." : "Baixar";
        campoLink.Enabled = !ocupado;
        linkAtualizar.Enabled = !ocupado;
        foreach (var b in botoesTipo) b.Enabled = !ocupado;
        foreach (var b in botoesQualidade) b.Enabled = !ocupado;
    }

    // =====================================================================
    //  LOGICA (o "backend" do programa)
    // =====================================================================
    async Task PrepararAsync()
    {
        Directory.CreateDirectory(pastaApp);
        Directory.CreateDirectory(pastaDownloads);

        temFfmpeg = ExisteNoPath("ffmpeg.exe") || File.Exists(Path.Combine(pastaApp, "ffmpeg.exe"));
        temDeno   = ExisteNoPath("deno.exe")   || File.Exists(Path.Combine(pastaApp, "deno.exe"));

        if (!File.Exists(CaminhoYtDlp))
        {
            await BaixarYtDlpAsync();
            if (!File.Exists(CaminhoYtDlp)) return; // deu erro: a mensagem ja esta na tela
        }

        var avisos = new List<string>();
        if (!temDeno)   avisos.Add("Falta o Deno (o YouTube pode falhar): winget install DenoLand.Deno");
        if (!temFfmpeg) avisos.Add("Falta o ffmpeg (MP3 e alta qualidade): winget install --id Gyan.FFmpeg");

        if (avisos.Count > 0)
            Status(string.Join(Environment.NewLine, avisos), CorAviso);
        else
            Status("Tudo pronto. Cole um link para começar.", CorTextoFraco);

        campoLink.Focus();
    }

    static bool ExisteNoPath(string arquivo)
    {
        var caminhos = (Environment.GetEnvironmentVariable("PATH") ?? "")
            .Split(';', StringSplitOptions.RemoveEmptyEntries);

        foreach (var pasta in caminhos)
        {
            try { if (File.Exists(Path.Combine(pasta.Trim(), arquivo))) return true; }
            catch { /* pasta invalida no PATH: ignora */ }
        }
        return false;
    }

    async Task BaixarYtDlpAsync()
    {
        BloquearTela(true);
        Status("Baixando o yt-dlp (só na primeira vez)...", CorTextoFraco);
        string temporario = CaminhoYtDlp + ".tmp";

        try
        {
            using var http = new HttpClient();
            http.DefaultRequestHeaders.UserAgent.ParseAdd("BaixadorSimples/1.0");
            using var resposta = await http.GetAsync(UrlYtDlp, HttpCompletionOption.ResponseHeadersRead);
            resposta.EnsureSuccessStatusCode();
            long? total = resposta.Content.Headers.ContentLength;

            {
                await using var origem = await resposta.Content.ReadAsStreamAsync();
                await using var destino = File.Create(temporario);
                var buffer = new byte[81920];
                long lidos = 0;
                int n;
                while ((n = await origem.ReadAsync(buffer)) > 0)
                {
                    await destino.WriteAsync(buffer.AsMemory(0, n));
                    lidos += n;
                    if (total > 0) DefinirProgresso(lidos * 100.0 / total.Value);
                }
            }

            File.Move(temporario, CaminhoYtDlp, true);
            DefinirProgresso(0);
        }
        catch (Exception ex)
        {
            Status("Não consegui baixar o yt-dlp: " + ex.Message, CorErro);
        }
        finally
        {
            BloquearTela(false);
        }
    }

    async Task BaixarAsync()
    {
        string link = campoLink.Text.Trim();
        if (link == "")
        {
            Status("Cole um link primeiro.", CorAviso);
            return;
        }
        if (!File.Exists(CaminhoYtDlp))
        {
            Status("yt-dlp não encontrado. Feche e abra o programa com internet.", CorErro);
            return;
        }
        if (tipo == "audio" && !temFfmpeg)
        {
            Status("Para MP3 é preciso o ffmpeg. No terminal: winget install --id Gyan.FFmpeg", CorAviso);
            return;
        }

        var argumentos = MontarArgumentos();
        argumentos.Add("--no-playlist");
        argumentos.Add("--newline");
        argumentos.Add("-o");
        argumentos.Add(Path.Combine(pastaDownloads, "%(title)s.%(ext)s"));
        if (File.Exists(Path.Combine(pastaApp, "ffmpeg.exe")))
        {
            argumentos.Add("--ffmpeg-location");
            argumentos.Add(pastaApp);
        }
        argumentos.Add(link);

        string msgOk = tipo == "video"
            ? "Pronto! Vídeo salvo em Downloads\\Baixador Simples."
            : "Pronto! Áudio salvo em Downloads\\Baixador Simples.";

        await RodarYtDlpAsync(argumentos, "Lendo o link...", msgOk);
    }

    // Traduz as escolhas (tipo + qualidade) em opcoes do yt-dlp.
    List<string> MontarArgumentos()
    {
        if (tipo == "audio")
        {
            string q = qualidade switch { "alta" => "0", "media" => "5", _ => "9" };
            return new List<string> { "-f", "ba/b", "-x", "--audio-format", "mp3", "--audio-quality", q };
        }

        if (temFfmpeg)
        {
            string formato = qualidade switch
            {
                "alta"  => "bv*+ba/b",
                "media" => "bv*[height<=720]+ba/b[height<=720]/b",
                _       => "wv*+wa/w"
            };
            return new List<string> { "-f", formato, "--merge-output-format", "mp4" };
        }

        // Sem ffmpeg: so formatos que ja vem com audio e video juntos.
        string simples = qualidade switch { "alta" => "b", "media" => "b[height<=720]/b", _ => "w" };
        return new List<string> { "-f", simples };
    }

    async Task RodarYtDlpAsync(List<string> argumentos, string msgInicio, string msgOk)
    {
        if (processo != null) return;

        var info = new ProcessStartInfo(CaminhoYtDlp)
        {
            UseShellExecute = false,
            CreateNoWindow = true,             // sem janela preta
            RedirectStandardOutput = true,     // lemos a saida para mostrar o progresso
            RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8,
            WorkingDirectory = pastaApp
        };
        foreach (var a in argumentos) info.ArgumentList.Add(a);

        ultimoErro = null;
        processo = new Process { StartInfo = info };
        processo.OutputDataReceived += (s, e) => AoReceberLinha(e.Data);
        processo.ErrorDataReceived  += (s, e) => AoReceberLinha(e.Data);

        BloquearTela(true);
        DefinirProgresso(0);
        Status(msgInicio, CorTextoFraco);

        try
        {
            processo.Start();
        }
        catch (Exception ex)
        {
            Status("Não consegui iniciar o yt-dlp: " + ex.Message, CorErro);
            processo = null;
            BloquearTela(false);
            return;
        }

        processo.BeginOutputReadLine();
        processo.BeginErrorReadLine();
        await processo.WaitForExitAsync();

        int codigo = processo.ExitCode;
        processo.Dispose();
        processo = null;
        BloquearTela(false);

        if (codigo == 0)
        {
            DefinirProgresso(100);
            Status(msgOk, CorOk);
        }
        else
        {
            DefinirProgresso(0);
            Status(ultimoErro ?? $"Algo deu errado (código {codigo}). Confira o link ou atualize o yt-dlp.", CorErro);
        }
    }

    // Chamado a cada linha que o yt-dlp escreve (em outra thread).
    void AoReceberLinha(string linha)
    {
        if (linha == null) return;

        if (linha.StartsWith("ERROR:"))
        {
            string msg = linha.Substring(6).Trim();
            if (msg.Length > 160) msg = msg.Substring(0, 160) + "...";
            ultimoErro = "Erro: " + msg;
        }

        // A tela so pode ser alterada pela thread da janela: por isso o BeginInvoke.
        try { BeginInvoke(new Action(() => AtualizarComLinha(linha))); } catch { /* janela fechando */ }
    }

    void AtualizarComLinha(string linha)
    {
        if (processo == null) return; // o download ja terminou

        var m = RegexProgresso.Match(linha);
        if (m.Success)
        {
            double pct = double.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture);
            DefinirProgresso(pct);
            var v = RegexVelocidade.Match(linha);
            Status($"Baixando... {pct:0}%" + (v.Success ? $"   ·   {v.Groups[1].Value}" : ""), CorTextoFraco);
        }
        else if (linha.StartsWith("[Merger]"))
        {
            Status("Juntando áudio e vídeo...", CorTextoFraco);
        }
        else if (linha.StartsWith("[ExtractAudio]"))
        {
            Status("Convertendo para MP3...", CorTextoFraco);
        }
    }
}
