using System.Diagnostics;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Baixae;

// A janela principal do baixaê.
public class JanelaPrincipal : Form
{
    // ---------- Configuracoes ----------
    const string UrlYtDlp = "https://github.com/yt-dlp/yt-dlp/releases/latest/download/yt-dlp.exe";
    const string UrlUltimaVersao = "https://api.github.com/repos/dnirow/baixae/releases/latest";
    const string UrlPerfil = "https://github.com/dnirow";

    // O yt-dlp fica em AppData\Local\baixae; os arquivos vao para Downloads\baixae.
    readonly string pastaApp = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "baixae");
    readonly string pastaDownloads = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads", "baixae");

    string CaminhoYtDlp => Path.Combine(pastaApp, "yt-dlp.exe");

    // ---------- Estado ----------
    string tipo = "video";        // "video" ou "audio"
    string qualidade = "alta";    // "alta", "media" ou "baixa"
    bool temFfmpeg;
    bool temDeno;
    Process processo;             // o yt-dlp rodando agora (null = nada rodando)
    bool cancelado;
    DateTime inicioDownload;

    // Preenchidos enquanto o yt-dlp trabalha (em outra thread, por isso "volatile")
    volatile string ultimoErro;
    volatile string arquivoFinal;
    volatile bool arquivoDefinitivo;
    volatile bool jaExistia;

    // ---------- Controles ----------
    Panel caixaLink;
    TextBox campoLink;
    BotaoPilula botaoBaixar;
    Label rotuloDica;
    Label rotuloStatus;
    Panel trilhoProgresso;
    Panel barraProgresso;
    LinkLabel linkNovaVersao;
    LinkLabel linkAtualizar;
    readonly List<BotaoPilula> botoesTipo = new();
    readonly List<BotaoPilula> botoesQualidade = new();
    readonly List<Control> bloqueaveis = new();

    // ---------- Regex para ler o que o yt-dlp escreve ----------
    static readonly Regex RxProgresso  = new(@"\[download\]\s+(\d+(?:\.\d+)?)%");
    static readonly Regex RxVelocidade = new(@"at\s+(\S+/s)");
    static readonly Regex RxMerger     = new(@"^\[Merger\] Merging formats into ""(.+)""$");
    static readonly Regex RxExtract    = new(@"^\[ExtractAudio\] Destination: (.+)$");
    static readonly Regex RxDestino    = new(@"^\[download\] Destination: (.+)$");
    static readonly Regex RxJaExiste   = new(@"^\[download\] (.+) has already been downloaded");
    static readonly Regex RxResolucao  = new(@"\((\d+)p\)\.\w+$");
    static readonly Regex RxParcial    = new(@"(\.part|\.ytdl|\.part-Frag\d+.*|\.temp\.\w+|\.f\d+(-\d+)?\.\w+)$");

    public JanelaPrincipal()
    {
        SuspendLayout();
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;

        Text = "baixaê";
        ClientSize = new Size(540, 530);
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        BackColor = Visual.Fundo;
        ForeColor = Visual.Branco;
        Font = Visual.Mono(10F);

        MontarTela();
        ResumeLayout(false);

        Shown += async (s, e) =>
        {
            await PrepararAsync();
            await VerificarNovaVersaoAsync();
        };

        FormClosing += (s, e) =>
        {
            try { if (processo != null && !processo.HasExited) processo.Kill(true); } catch { }
        };
    }

    // =====================================================================
    //  MONTAGEM DA TELA (frontend)
    // =====================================================================
    void MontarTela()
    {
        // Titulo
        Controls.Add(new Label
        {
            Text = "baixaê",
            Font = Visual.Mono(28F, FontStyle.Bold),
            ForeColor = Visual.Branco,
            Location = new Point(0, 26),
            Size = new Size(540, 56),
            TextAlign = ContentAlignment.MiddleCenter
        });
        Controls.Add(new Label
        {
            Text = "cole o link, escolha e baixe.",
            Font = Visual.Mono(9F),
            ForeColor = Visual.TextoFraco,
            Location = new Point(0, 82),
            Size = new Size(540, 22),
            TextAlign = ContentAlignment.MiddleCenter
        });

        // Caixa do link (borda arredondada desenhada por nos)
        caixaLink = new Panel { Location = new Point(40, 124), Size = new Size(370, 42), BackColor = Visual.Fundo };
        campoLink = new TextBox
        {
            BorderStyle = BorderStyle.None,
            BackColor = Visual.Fundo,
            ForeColor = Visual.Branco,
            Font = Visual.Mono(10.5F),
            PlaceholderText = "cole o link aqui",
            Location = new Point(16, 12),
            Width = 338
        };
        caixaLink.Controls.Add(campoLink);
        caixaLink.Layout += (s, e) =>
        {
            campoLink.Left = 16;
            campoLink.Width = caixaLink.Width - 32;
            campoLink.Top = (caixaLink.Height - campoLink.Height) / 2;
        };
        caixaLink.Paint += DesenharBordaDoLink;
        campoLink.Enter += (s, e) => caixaLink.Invalidate();
        campoLink.Leave += (s, e) => caixaLink.Invalidate();
        campoLink.KeyDown += async (s, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                await AoClicarBaixarAsync();
            }
        };
        Controls.Add(caixaLink);
        bloqueaveis.Add(campoLink);

        var botaoColar = Pilula("colar", 420, 124, 80, 42);
        botaoColar.Click += (s, e) =>
        {
            if (Clipboard.ContainsText()) campoLink.Text = Clipboard.GetText().Trim();
        };
        bloqueaveis.Add(botaoColar);

        // Formato
        Rotulo("formato", 42, 184);
        botoesTipo.Add(Opcao("vídeo", "video", 40, 206, 226, true));
        botoesTipo.Add(Opcao("áudio (mp3)", "audio", 274, 206, 226, true));

        // Qualidade
        Rotulo("qualidade", 42, 256);
        botoesQualidade.Add(Opcao("alta", "alta", 40, 278, 148, false));
        botoesQualidade.Add(Opcao("média", "media", 196, 278, 148, false));
        botoesQualidade.Add(Opcao("baixa", "baixa", 352, 278, 148, false));

        rotuloDica = new Label
        {
            Font = Visual.Mono(8.5F),
            ForeColor = Visual.TextoFraco,
            Location = new Point(40, 322),
            Size = new Size(460, 20),
            TextAlign = ContentAlignment.MiddleCenter
        };
        Controls.Add(rotuloDica);

        // Botao principal (vira "cancelar" durante o download)
        botaoBaixar = Pilula("baixar", 40, 352, 460, 48);
        botaoBaixar.Destaque = true;
        botaoBaixar.Font = Visual.Mono(11F, FontStyle.Bold);
        botaoBaixar.Click += async (s, e) => await AoClicarBaixarAsync();

        // Barra de progresso
        trilhoProgresso = new Panel { Location = new Point(40, 416), Size = new Size(460, 4), BackColor = Visual.Pilula };
        barraProgresso = new Panel { Location = new Point(0, 0), Size = new Size(0, 4), BackColor = Visual.Branco };
        trilhoProgresso.Controls.Add(barraProgresso);
        Controls.Add(trilhoProgresso);

        rotuloStatus = new Label
        {
            Font = Visual.Mono(8.5F),
            ForeColor = Visual.TextoFraco,
            Location = new Point(40, 428),
            Size = new Size(460, 36),
            TextAlign = ContentAlignment.TopCenter
        };
        Controls.Add(rotuloStatus);

        // Aviso de versao nova (escondido ate existir uma)
        linkNovaVersao = Link("", 0, 466, Visual.Aviso);
        linkNovaVersao.AutoSize = false;
        linkNovaVersao.Size = new Size(540, 20);
        linkNovaVersao.TextAlign = ContentAlignment.MiddleCenter;
        linkNovaVersao.Visible = false;
        linkNovaVersao.LinkClicked += (s, e) => AbrirNoNavegador(linkNovaVersao.Tag as string);

        // Rodape: assinatura + cafe | abrir pasta + atualizar
        var assinatura = Link("feito por dnirow · ☕ me paga um café", 40, 498, Visual.TextoFraco);
        assinatura.Links.Clear();
        assinatura.Links.Add(10, 6, "perfil");
        int inicioCafe = assinatura.Text.IndexOf('☕');
        assinatura.Links.Add(inicioCafe, assinatura.Text.Length - inicioCafe, "cafe");
        assinatura.LinkClicked += (s, e) =>
        {
            if ((string)e.Link.LinkData == "perfil") AbrirNoNavegador(UrlPerfil);
            else using (var cafe = new JanelaCafe()) cafe.ShowDialog(this);
        };

        linkAtualizar = Link("pasta · atualizar", 0, 498, Visual.TextoFraco);
        linkAtualizar.Links.Clear();
        linkAtualizar.Links.Add(0, 5, "pasta");
        linkAtualizar.Links.Add(8, 9, "atualizar");
        linkAtualizar.Left = 500 - linkAtualizar.PreferredWidth;
        linkAtualizar.LinkClicked += async (s, e) =>
        {
            if ((string)e.Link.LinkData == "pasta")
            {
                Directory.CreateDirectory(pastaDownloads);
                Process.Start("explorer.exe", pastaDownloads);
            }
            else if (processo == null)
            {
                await RodarYtDlpAsync(new List<string> { "-U" }, "atualizando o yt-dlp...", "yt-dlp atualizado.");
            }
        };

        AtualizarSelecao();
    }

    void DesenharBordaDoLink(object sender, PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var cor = campoLink.Focused ? Visual.Branco : Visual.Borda;
        var r = new Rectangle(1, 1, caixaLink.Width - 3, caixaLink.Height - 3);
        using var caminho = Visual.Arredondado(r, 12);
        using var caneta = new Pen(cor, 1.5F);
        g.DrawPath(caneta, caminho);
    }

    Label Rotulo(string texto, int x, int y)
    {
        var r = new Label
        {
            Text = texto,
            Font = Visual.Mono(8.5F),
            ForeColor = Visual.TextoFraco,
            Location = new Point(x, y),
            AutoSize = true
        };
        Controls.Add(r);
        return r;
    }

    LinkLabel Link(string texto, int x, int y, Color cor)
    {
        var l = new LinkLabel
        {
            Text = texto,
            Font = Visual.Mono(8.5F),
            Location = new Point(x, y),
            AutoSize = true,
            ForeColor = cor,
            LinkColor = cor,
            ActiveLinkColor = Visual.Branco,
            DisabledLinkColor = Visual.Desativado,
            LinkBehavior = LinkBehavior.HoverUnderline
        };
        Controls.Add(l);
        return l;
    }

    BotaoPilula Pilula(string texto, int x, int y, int largura, int altura)
    {
        var b = new BotaoPilula { Text = texto, Location = new Point(x, y), Size = new Size(largura, altura) };
        Controls.Add(b);
        return b;
    }

    BotaoPilula Opcao(string texto, string valor, int x, int y, int largura, bool ehTipo)
    {
        var b = Pilula(texto, x, y, largura, 38);
        b.Tag = valor;
        b.Click += (s, e) =>
        {
            if (ehTipo) tipo = valor; else qualidade = valor;
            AtualizarSelecao();
        };
        bloqueaveis.Add(b);
        return b;
    }

    // Marca o botao escolhido e explica a qualidade.
    void AtualizarSelecao()
    {
        foreach (var b in botoesTipo) b.Selecionado = (string)b.Tag == tipo;
        foreach (var b in botoesQualidade) b.Selecionado = (string)b.Tag == qualidade;

        rotuloDica.Text = (tipo, qualidade) switch
        {
            ("video", "alta")  => "a melhor resolução disponível (até 4K)",
            ("video", "media") => "até 720p, equilíbrio entre qualidade e tamanho",
            ("video", "baixa") => "até 360p, arquivo leve",
            ("audio", "alta")  => "mp3 ~245 kbps (limitado à qualidade original)",
            ("audio", "media") => "mp3 ~130 kbps",
            _                  => "mp3 ~65 kbps, arquivo leve"
        };
    }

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
        foreach (var c in bloqueaveis) c.Enabled = !ocupado;
        linkAtualizar.Enabled = !ocupado;
        botaoBaixar.Text = ocupado ? "cancelar" : "baixar";
    }

    static void AbrirNoNavegador(string url)
    {
        if (string.IsNullOrEmpty(url)) return;
        try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); } catch { }
    }

    // =====================================================================
    //  LOGICA (backend)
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
        if (!temDeno)   avisos.Add("falta o deno (youtube pode falhar): winget install DenoLand.Deno");
        if (!temFfmpeg) avisos.Add("falta o ffmpeg (mp3 e alta qualidade): winget install --id Gyan.FFmpeg");

        if (avisos.Count > 0) Status(string.Join(Environment.NewLine, avisos), Visual.Aviso);
        else Status("tudo pronto.", Visual.TextoFraco);

        campoLink.Focus();
    }

    static bool ExisteNoPath(string arquivo)
    {
        foreach (var pasta in (Environment.GetEnvironmentVariable("PATH") ?? "").Split(';', StringSplitOptions.RemoveEmptyEntries))
        {
            try { if (File.Exists(Path.Combine(pasta.Trim(), arquivo))) return true; }
            catch { /* pasta invalida no PATH */ }
        }
        return false;
    }

    async Task BaixarYtDlpAsync()
    {
        BloquearTela(true);
        botaoBaixar.Enabled = false;
        Status("baixando o yt-dlp (só na primeira vez)...", Visual.TextoFraco);
        string temporario = CaminhoYtDlp + ".tmp";
        try
        {
            using var http = new HttpClient();
            http.DefaultRequestHeaders.UserAgent.ParseAdd("baixae");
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
            Status("não consegui baixar o yt-dlp: " + ex.Message, Visual.Erro);
        }
        finally
        {
            BloquearTela(false);
            botaoBaixar.Enabled = true;
        }
    }

    // Pergunta ao GitHub (API) qual e a versao mais nova. Se falhar, nao faz nada.
    async Task VerificarNovaVersaoAsync()
    {
        try
        {
            using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(8) };
            http.DefaultRequestHeaders.UserAgent.ParseAdd("baixae");
            string json = await http.GetStringAsync(UrlUltimaVersao);

            using var doc = JsonDocument.Parse(json);
            string tag = doc.RootElement.GetProperty("tag_name").GetString() ?? "";
            string url = doc.RootElement.GetProperty("html_url").GetString();

            var atual = Normalizar(typeof(JanelaPrincipal).Assembly.GetName().Version);
            if (Version.TryParse(tag.TrimStart('v', 'V'), out var remota) && Normalizar(remota) > atual)
            {
                linkNovaVersao.Text = $"nova versão disponível ({tag}) · baixar";
                linkNovaVersao.Tag = url;
                linkNovaVersao.Visible = true;
            }
        }
        catch { /* sem internet ou sem release: tudo bem */ }
    }

    static Version Normalizar(Version v) => v == null ? new Version(0, 0, 0) : new Version(v.Major, v.Minor, Math.Max(v.Build, 0));

    async Task AoClicarBaixarAsync()
    {
        // Se ja esta baixando, o botao funciona como "cancelar".
        if (processo != null)
        {
            cancelado = true;
            try { processo.Kill(true); } catch { }
            return;
        }
        await BaixarAsync();
    }

    async Task BaixarAsync()
    {
        string link = campoLink.Text.Trim();
        if (link == "") { Status("cole um link primeiro.", Visual.Aviso); return; }
        if (!File.Exists(CaminhoYtDlp)) { Status("yt-dlp não encontrado. feche e abra o app com internet.", Visual.Erro); return; }
        if (tipo == "audio" && !temFfmpeg) { Status("para mp3 é preciso o ffmpeg: winget install --id Gyan.FFmpeg", Visual.Aviso); return; }

        var argumentos = MontarArgumentos();
        argumentos.Add("--no-playlist");
        argumentos.Add("--newline");
        argumentos.Add("-o");
        // No video, a resolucao entra no nome (ex.: "Musica (720p).mp4").
        string modeloNome = tipo == "video" ? "%(title)s (%(height)sp).%(ext)s" : "%(title)s.%(ext)s";
        argumentos.Add(Path.Combine(pastaDownloads, modeloNome));
        if (File.Exists(Path.Combine(pastaApp, "ffmpeg.exe")))
        {
            argumentos.Add("--ffmpeg-location");
            argumentos.Add(pastaApp);
        }
        argumentos.Add(link);

        await RodarYtDlpAsync(argumentos, "lendo o link...", null);
    }

    // Traduz as escolhas em opcoes do yt-dlp.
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
                _       => "bv*[height<=360]+ba/b[height<=360]/w"
            };
            return new List<string> { "-f", formato, "--merge-output-format", "mp4" };
        }

        // Sem ffmpeg: so formatos que ja vem com audio e video juntos.
        string simples = qualidade switch { "alta" => "b", "media" => "b[height<=720]/b", _ => "b[height<=360]/w" };
        return new List<string> { "-f", simples };
    }

    async Task RodarYtDlpAsync(List<string> argumentos, string msgInicio, string msgOk)
    {
        if (processo != null) return;

        var info = new ProcessStartInfo(CaminhoYtDlp)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8,
            WorkingDirectory = pastaApp
        };
        foreach (var a in argumentos) info.ArgumentList.Add(a);

        ultimoErro = null;
        arquivoFinal = null;
        arquivoDefinitivo = false;
        jaExistia = false;
        cancelado = false;
        inicioDownload = DateTime.Now;

        processo = new Process { StartInfo = info };
        processo.OutputDataReceived += (s, e) => AoReceberLinha(e.Data);
        processo.ErrorDataReceived  += (s, e) => AoReceberLinha(e.Data);

        BloquearTela(true);
        DefinirProgresso(0);
        Status(msgInicio, Visual.TextoFraco);

        try
        {
            processo.Start();
        }
        catch (Exception ex)
        {
            Status("não consegui iniciar o yt-dlp: " + ex.Message, Visual.Erro);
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

        if (cancelado)
        {
            DefinirProgresso(0);
            LimparArquivosParciais();
            Status("download cancelado.", Visual.Aviso);
        }
        else if (codigo != 0)
        {
            DefinirProgresso(0);
            Status(ultimoErro ?? $"algo deu errado (código {codigo}). confira o link ou atualize o yt-dlp.", Visual.Erro);
        }
        else if (msgOk != null)
        {
            DefinirProgresso(100);
            Status(msgOk, Visual.Ok);
        }
        else
        {
            DefinirProgresso(100);
            MostrarResultado();
        }
    }

    // Mostra o que realmente foi baixado: resolucao/qualidade e tamanho.
    void MostrarResultado()
    {
        string caminho = arquivoFinal;
        var partes = new List<string>();

        if (tipo == "video")
        {
            var m = caminho == null ? Match.Empty : RxResolucao.Match(caminho);
            if (m.Success) partes.Add(m.Groups[1].Value + "p");
            if (!temFfmpeg) partes.Add("qualidade limitada (sem ffmpeg)");
        }
        else
        {
            partes.Add(qualidade switch { "alta" => "mp3 ~245 kbps", "media" => "mp3 ~130 kbps", _ => "mp3 ~65 kbps" });
        }

        if (caminho != null && File.Exists(caminho))
        {
            double mb = new FileInfo(caminho).Length / 1024.0 / 1024.0;
            partes.Add(mb.ToString("0.#", CultureInfo.GetCultureInfo("pt-BR")) + " MB");
        }

        string detalhes = partes.Count > 0 ? " · " + string.Join(" · ", partes) : "";

        if (jaExistia)
            Status("esse arquivo já estava na pasta" + detalhes, Visual.Aviso);
        else
            Status("✓ pronto" + detalhes + Environment.NewLine + "salvo em Downloads\\baixae", Visual.Ok);
    }

    // Apaga os pedacos de arquivo que um download cancelado deixa para tras.
    void LimparArquivosParciais()
    {
        try
        {
            foreach (var arquivo in Directory.GetFiles(pastaDownloads))
            {
                var info = new FileInfo(arquivo);
                if (info.LastWriteTime >= inicioDownload.AddSeconds(-2) && RxParcial.IsMatch(info.Name))
                {
                    try { info.Delete(); } catch { /* arquivo ainda em uso: ignora */ }
                }
            }
        }
        catch { }
    }

    // Chamado a cada linha que o yt-dlp escreve (em outra thread).
    void AoReceberLinha(string linha)
    {
        if (linha == null) return;

        Match m;
        if ((m = RxMerger.Match(linha)).Success || (m = RxExtract.Match(linha)).Success)
        {
            arquivoFinal = m.Groups[1].Value.Trim();
            arquivoDefinitivo = true;
        }
        else if ((m = RxJaExiste.Match(linha)).Success)
        {
            arquivoFinal = m.Groups[1].Value.Trim();
            jaExistia = true;
        }
        else if (!arquivoDefinitivo && (m = RxDestino.Match(linha)).Success)
        {
            arquivoFinal = m.Groups[1].Value.Trim();
        }

        if (linha.StartsWith("ERROR:"))
        {
            string msg = linha.Substring(6).Trim();
            if (msg.Length > 160) msg = msg.Substring(0, 160) + "...";
            ultimoErro = "erro: " + msg;
        }

        // A tela so pode ser alterada pela thread da janela: por isso o BeginInvoke.
        try { BeginInvoke(new Action(() => AtualizarComLinha(linha))); } catch { /* janela fechando */ }
    }

    void AtualizarComLinha(string linha)
    {
        if (processo == null || cancelado) return;

        var m = RxProgresso.Match(linha);
        if (m.Success)
        {
            double pct = double.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture);
            DefinirProgresso(pct);
            var v = RxVelocidade.Match(linha);
            Status($"baixando... {pct:0}%" + (v.Success ? $"  ·  {v.Groups[1].Value}" : ""), Visual.TextoFraco);
        }
        else if (linha.StartsWith("[Merger]"))
        {
            Status("juntando áudio e vídeo...", Visual.TextoFraco);
        }
        else if (linha.StartsWith("[ExtractAudio]"))
        {
            Status("convertendo para mp3...", Visual.TextoFraco);
        }
    }
}
