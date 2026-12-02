using System.Runtime.InteropServices;
using System.Diagnostics;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO.Compression;
using System.Security.Cryptography;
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
    const string UrlRepositorio = "https://github.com/dnirow/baixae";
    const string UrlFfmpeg = "https://github.com/yt-dlp/FFmpeg-Builds/releases/download/latest/ffmpeg-master-latest-win64-gpl.zip";
    const string UrlDeno = "https://github.com/denoland/deno/releases/latest/download/deno-x86_64-pc-windows-msvc.zip";

    // O yt-dlp fica em AppData\Local\baixae; os arquivos vao para Downloads\baixae.
    readonly string pastaApp = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "baixae");
    string pastaDownloads = Path.Combine(
        PastaDownloadsDoWindows(), "baixae");
    Configuracao config = Configuracao.Carregar();

    string CaminhoYtDlp => Path.Combine(pastaApp, "yt-dlp.exe");
    string FfmpegProprio => Path.Combine(pastaApp, "ffmpeg.exe");
    string DenoProprio => Path.Combine(pastaApp, "deno.exe");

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

    // Informacoes da versao nova (preenchidas pela consulta ao GitHub)
    string novaVersaoTag, novaVersaoPagina, novaVersaoExe, novaVersaoDigest;

    // ---------- Controles ----------
    Panel caixaLink;
    TextBox campoLink;
    TextBox campoInicio;
    TextBox campoFim;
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
    static readonly Regex RxProgresso = new(@"\[download\]\s+(\d+(?:\.\d+)?)%");
    static readonly Regex RxVelocidade = new(@"at\s+(\S+/s)");
    static readonly Regex RxMerger = new(@"^\[Merger\] Merging formats into ""(.+)""$");
    static readonly Regex RxExtract = new(@"^\[ExtractAudio\] Destination: (.+)$");
    static readonly Regex RxDestino = new(@"^\[download\] Destination: (.+)$");
    static readonly Regex RxJaExiste = new(@"^\[download\] (.+) has already been downloaded");
    static readonly Regex RxResolucao = new(@"\((\d+)p\)\.\w+$");
    static readonly Regex RxParcial = new(@"(\.part|\.ytdl|\.part-Frag\d+.*|\.temp\.\w+|\.f\d+(-\d+)?\.\w+)$");

    public JanelaPrincipal()
    {
        SuspendLayout();
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;

        Text = "baixaê";
        ClientSize = new Size(540, 580);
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

        // Link para as opções avançadas, na linha do rótulo "qualidade"
        var linkAvancado = Link("⚙ avançado", 0, 256, Visual.TextoFraco);
        linkAvancado.Left = 500 - linkAvancado.PreferredWidth;
        linkAvancado.LinkClicked += (s, e) => AbrirAvancado();
        bloqueaveis.Add(linkAvancado);

        rotuloDica = new Label
        {
            Font = Visual.Mono(8.5F),
            ForeColor = Visual.TextoFraco,
            Location = new Point(40, 322),
            Size = new Size(460, 20),
            TextAlign = ContentAlignment.MiddleCenter
        };
        Controls.Add(rotuloDica);
        // Trecho (opcional): baixar só uma parte do vídeo
        Rotulo("trecho (opcional)", 42, 362);
        campoInicio = CampoTempo("ex: 1:30", 200, 354);
        Controls.Add(new Label { Text = "até", Font = Visual.Mono(8.5F), ForeColor = Visual.TextoFraco, Location = new Point(332, 362), AutoSize = true });
        campoFim = CampoTempo("ex: 2:45", 380, 354);

        // Botao principal (vira "cancelar" durante o download)
        botaoBaixar = Pilula("baixar", 40, 402, 460, 48);
        botaoBaixar.Destaque = true;
        botaoBaixar.Font = Visual.Mono(11F, FontStyle.Bold);
        botaoBaixar.Click += async (s, e) => await AoClicarBaixarAsync();

        // Barra de progresso
        trilhoProgresso = new Panel { Location = new Point(40, 466), Size = new Size(460, 4), BackColor = Visual.Pilula };
        barraProgresso = new Panel { Location = new Point(0, 0), Size = new Size(0, 4), BackColor = Visual.Branco };
        trilhoProgresso.Controls.Add(barraProgresso);
        Controls.Add(trilhoProgresso);

        rotuloStatus = new Label
        {
            Font = Visual.Mono(8.5F),
            ForeColor = Visual.TextoFraco,
            Location = new Point(40, 478),
            Size = new Size(460, 36),
            TextAlign = ContentAlignment.TopCenter
        };
        Controls.Add(rotuloStatus);

        // Aviso de versao nova (escondido ate existir uma)
        linkNovaVersao = Link("", 0, 516, Visual.Aviso);
        linkNovaVersao.AutoSize = false;
        linkNovaVersao.Size = new Size(540, 20);
        linkNovaVersao.TextAlign = ContentAlignment.MiddleCenter;
        linkNovaVersao.Visible = false;
        linkNovaVersao.LinkClicked += async (s, e) => await AtualizarAppAsync();

        // Rodape: assinatura + cafe | abrir pasta + atualizar
        var assinatura = Link("feito por dnirow · ☕ me paga um café", 40, 548, Visual.TextoFraco);
        assinatura.Links.Clear();
        assinatura.Links.Add(10, 6, "perfil");
        int inicioCafe = assinatura.Text.IndexOf('☕');
        assinatura.Links.Add(inicioCafe, assinatura.Text.Length - inicioCafe, "cafe");
        assinatura.LinkClicked += (s, e) =>
        {
            if ((string)e.Link.LinkData == "perfil") AbrirNoNavegador(UrlPerfil);
            else using (var cafe = new JanelaCafe()) cafe.ShowDialog(this);
        };

        linkAtualizar = Link("github · pasta · yt-dlp", 0, 548, Visual.TextoFraco);
        linkAtualizar.Links.Clear();
        linkAtualizar.Links.Add(0, 6, "github");
        linkAtualizar.Links.Add(9, 5, "pasta");
        linkAtualizar.Links.Add(17, 6, "ytdlp");
        linkAtualizar.Left = 500 - linkAtualizar.PreferredWidth;
        new ToolTip().SetToolTip(linkAtualizar, "github: repositório oficial  ·  pasta: seus downloads  ·  yt-dlp: atualizar o yt-dlp");
        linkAtualizar.LinkClicked += async (s, e) =>
        {
            switch ((string)e.Link.LinkData)
            {
                case "github":
                    AbrirNoNavegador(UrlRepositorio);
                    break;
                case "pasta":
                    var menu = new ContextMenuStrip();
                    menu.Items.Add("abrir pasta", null, (s2, e2) => AbrirPasta());
                    menu.Items.Add("escolher outra pasta...", null, (s2, e2) => EscolherPasta());
                    menu.Show(Cursor.Position);
                    break;
                default:
                    if (processo == null && File.Exists(CaminhoYtDlp))
                        await RodarYtDlpAsync(new List<string> { "-U" }, "atualizando o yt-dlp...", "yt-dlp atualizado.");
                    break;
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

    // Cria um campo pequeno para digitar um tempo (ex: 1:30).
    TextBox CampoTempo(string dica, int x, int y)
    {
        var campo = new TextBox
        {
            PlaceholderText = dica,
            Font = Visual.Mono(10F),
            BackColor = Visual.Pilula,
            ForeColor = Visual.Branco,
            BorderStyle = BorderStyle.FixedSingle,
            TextAlign = HorizontalAlignment.Center,
            Location = new Point(x, y),
            Width = 120
        };
        Controls.Add(campo);
        bloqueaveis.Add(campo);   // fica desativado durante o download
        return campo;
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
        botoesTipo[1].Text = "áudio (" + config.FormatoAudio + ")";
                // O botão de vídeo mostra o que está diferente do padrão
        var extrasVideo = new List<string>();
        if (config.Resolucao != "") extrasVideo.Add("até " + config.Resolucao + "p");
        if (config.FormatoVideo != "mp4") extrasVideo.Add(config.FormatoVideo);
        if (config.Compatibilidade) extrasVideo.Add("h.264");
        botoesTipo[0].Text = extrasVideo.Count > 0 ? "vídeo (" + string.Join(" · ", extrasVideo) + ")" : "vídeo";
        
        // Os botões de qualidade só ficam ativos quando fazem diferença
        bool botoesValem = tipo == "video"
            ? config.Resolucao == ""
            : config.FormatoAudio != "flac" && config.FormatoAudio != "wav" && config.FormatoAudio != "original";
        foreach (var b in botoesQualidade) b.Enabled = botoesValem;

        rotuloDica.Text = (tipo, qualidade) switch
        {
            ("video", "alta") => "a melhor resolução disponível (até 4K)",
            ("video", "media") => "até 720p, equilíbrio entre qualidade e tamanho",
            ("video", "baixa") => "até 360p, arquivo leve",
            ("audio", "alta") => "mp3 ~245 kbps (limitado à qualidade original)",
            ("audio", "media") => "mp3 ~130 kbps",
            _ => "mp3 ~65 kbps, arquivo leve"
        };

        // Avisa quando o modo avançado está mudando algo
                if (tipo == "video" && config.Resolucao != "")
            rotuloDica.Text = "⚙ resolução definida no avançado: até " + config.Resolucao + "p";
        else if (tipo == "video" && (config.FormatoVideo != "mp4" || config.Compatibilidade))
            rotuloDica.Text = "⚙ avançado ativo: veja as opções avançadas";
        else if (tipo == "audio" && config.FormatoAudio != "mp3")
            rotuloDica.Text = "⚙ avançado: áudio em " + config.FormatoAudio;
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
                if (!ocupado) AtualizarSelecao();
    }

    // Abre a pasta de downloads no Explorador de Arquivos.
    // Abre a janela de opções avançadas.
    void AbrirAvancado()
    {
        using var janela = new JanelaAvancado(config);
        if (janela.ShowDialog(this) == DialogResult.OK)
            AtualizarSelecao();
    }

    void AbrirPasta()
    {
        try
        {
            Directory.CreateDirectory(pastaDownloads);
            Process.Start("explorer.exe", pastaDownloads);
        }
        catch (Exception ex)
        {
            Status("não consegui abrir a pasta: " + ex.Message, Visual.Erro);
        }
    }

    // Deixa o usuário escolher outra pasta e lembra a escolha.
    void EscolherPasta()
    {
        using var dialogo = new FolderBrowserDialog
        {
            Description = "escolha onde salvar os downloads",
            UseDescriptionForTitle = true,
            SelectedPath = pastaDownloads
        };
        if (dialogo.ShowDialog(this) != DialogResult.OK) return;

        string escolhida = dialogo.SelectedPath;

        // Testa se dá para gravar na pasta escolhida
        try
        {
            string teste = Path.Combine(escolhida, ".teste-baixae");
            File.WriteAllText(teste, "");
            File.Delete(teste);
        }
        catch
        {
            Status("não tenho permissão para salvar nessa pasta. escolha outra.", Visual.Erro);
            return;
        }

        pastaDownloads = escolhida;
        config.PastaDownloads = escolhida;
        config.Salvar();
        Status("pasta alterada: " + escolhida, Visual.Ok);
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
        if (!string.IsNullOrEmpty(config.PastaDownloads))
            pastaDownloads = config.PastaDownloads;
        Directory.CreateDirectory(pastaDownloads);
        ApagarVersaoAntiga();

        DetectarComponentes();

        // Monta a lista do que falta (o yt-dlp e sempre a copia propria do app).
        var faltando = new List<Componente>();
        if (!File.Exists(CaminhoYtDlp)) faltando.Add(Componente.YtDlp);
        if (!temFfmpeg) faltando.Add(Componente.Ffmpeg);
        if (!temDeno) faltando.Add(Componente.Deno);

        if (faltando.Count > 0)
        {
            using var janela = new JanelaComponentes(faltando);
            if (janela.ShowDialog(this) == DialogResult.OK)
                await InstalarComponentesAsync(faltando);
            DetectarComponentes();
        }

        var avisos = new List<string>();
        if (!File.Exists(CaminhoYtDlp)) avisos.Add("falta o yt-dlp: sem ele não dá para baixar.");
        if (!temDeno) avisos.Add("falta o deno: o youtube pode falhar.");
        if (!temFfmpeg) avisos.Add("falta o ffmpeg: sem mp3 e sem alta qualidade.");

        if (avisos.Count > 0)
            Status(string.Join(Environment.NewLine, avisos) + Environment.NewLine + "feche e abra o app para instalar.", Visual.Aviso);
        else
            Status("tudo pronto.", Visual.TextoFraco);

        campoLink.Focus();
    }

    // Procura o ffmpeg e o deno: primeiro na pasta do app, depois no sistema.
    void DetectarComponentes()
    {
        temFfmpeg = File.Exists(FfmpegProprio) || AcharNoSistema("ffmpeg.exe") != null;
        temDeno = File.Exists(DenoProprio) || AcharNoSistema("deno.exe") != null;
    }

    // Pergunta ao Windows onde fica a pasta Downloads de verdade
    // (ela pode ter sido movida para outro disco, por exemplo).
    static string PastaDownloadsDoWindows()
    {
        var idDownloads = new Guid("374DE290-123F-4565-9164-39C4925E467B");
        if (SHGetKnownFolderPath(idDownloads, 0, IntPtr.Zero, out string caminho) == 0)
            return caminho;

        // Se der errado, usa o caminho padrao
        return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    static extern int SHGetKnownFolderPath(
        [MarshalAs(UnmanagedType.LPStruct)] Guid rfid, uint dwFlags, IntPtr hToken, out string pszPath);
    static string AcharNoSistema(string arquivo)
    {
        var pastas = (Environment.GetEnvironmentVariable("PATH") ?? "")
            .Split(';', StringSplitOptions.RemoveEmptyEntries).ToList();
        // Onde o winget coloca os atalhos dos programas instalados por ele
        pastas.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Microsoft", "WinGet", "Links"));

        foreach (var pasta in pastas)
        {
            try
            {
                string caminho = Path.Combine(pasta.Trim(), arquivo);
                if (File.Exists(caminho)) return caminho;
            }
            catch { /* pasta invalida no PATH */ }
        }
        return null;
    }

    async Task InstalarComponentesAsync(List<Componente> componentes)
    {
        BloquearTela(true);
        botaoBaixar.Enabled = false;
        try
        {
            foreach (var c in componentes)
            {
                if (c == Componente.YtDlp)
                {
                    await BaixarArquivoAsync(UrlYtDlp, CaminhoYtDlp, "yt-dlp");
                }
                else
                {
                    string zip = Path.Combine(pastaApp, c.Nome + ".zip");
                    await BaixarArquivoAsync(c == Componente.Ffmpeg ? UrlFfmpeg : UrlDeno, zip, c.Nome);
                    Status($"preparando {c.Nome}...", Visual.TextoFraco);
                    string[] quero = c == Componente.Ffmpeg ? new[] { "ffmpeg.exe", "ffprobe.exe" } : new[] { "deno.exe" };
                    await Task.Run(() => ExtrairDoZip(zip, quero));
                    File.Delete(zip);
                }
            }
            DefinirProgresso(0);
        }
        catch (Exception ex)
        {
            DefinirProgresso(0);
            Status("não consegui instalar: " + ex.Message, Visual.Erro);
            await Task.Delay(3000);
        }
        finally
        {
            BloquearTela(false);
            botaoBaixar.Enabled = true;
        }
    }

    // Tira do .zip so os arquivos que interessam e coloca na pasta do app.
    void ExtrairDoZip(string zip, string[] arquivos)
    {
        using var arquivoZip = ZipFile.OpenRead(zip);
        foreach (var entrada in arquivoZip.Entries)
        {
            if (arquivos.Contains(entrada.Name, StringComparer.OrdinalIgnoreCase))
                entrada.ExtractToFile(Path.Combine(pastaApp, entrada.Name), true);
        }
    }

    // Baixa um arquivo mostrando o progresso. Grava primeiro num .tmp para nao deixar arquivo quebrado.
    async Task BaixarArquivoAsync(string url, string destino, string nome)
    {
        Status($"baixando {nome}...", Visual.TextoFraco);
        string temporario = destino + ".tmp";

        using var http = new HttpClient();
        http.DefaultRequestHeaders.UserAgent.ParseAdd("baixae");
        using var resposta = await http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead);
        resposta.EnsureSuccessStatusCode();
        long? total = resposta.Content.Headers.ContentLength;
        {
            await using var origem = await resposta.Content.ReadAsStreamAsync();
            await using var saida = File.Create(temporario);
            var buffer = new byte[81920];
            long lidos = 0;
            int n, ultimaPct = -1;
            while ((n = await origem.ReadAsync(buffer)) > 0)
            {
                await saida.WriteAsync(buffer.AsMemory(0, n));
                lidos += n;
                if (total > 0)
                {
                    int pct = (int)(lidos * 100 / total.Value);
                    if (pct != ultimaPct)
                    {
                        ultimaPct = pct;
                        DefinirProgresso(pct);
                        Status($"baixando {nome}... {pct}%  ·  {lidos / 1048576.0:0} de {total.Value / 1048576.0:0} MB", Visual.TextoFraco);
                    }
                }
            }
        }
        File.Move(temporario, destino, true);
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
            var raiz = doc.RootElement;
            string tag = raiz.GetProperty("tag_name").GetString() ?? "";

            var atual = Normalizar(typeof(JanelaPrincipal).Assembly.GetName().Version);
            if (!Version.TryParse(tag.TrimStart('v', 'V'), out var remota) || Normalizar(remota) <= atual)
                return;

            novaVersaoTag = tag;
            novaVersaoPagina = raiz.GetProperty("html_url").GetString();
            foreach (var arquivo in raiz.GetProperty("assets").EnumerateArray())
            {
                if (arquivo.GetProperty("name").GetString() == "Baixae.exe")
                {
                    novaVersaoExe = arquivo.GetProperty("browser_download_url").GetString();
                    if (arquivo.TryGetProperty("digest", out var digest) && digest.ValueKind == JsonValueKind.String)
                        novaVersaoDigest = digest.GetString();
                }
            }

            linkNovaVersao.Text = $"nova versão disponível ({tag}) · atualizar agora";
            linkNovaVersao.Visible = true;
        }
        catch { /* sem internet ou sem release: tudo bem */ }
    }

    static Version Normalizar(Version v) => v == null ? new Version(0, 0, 0) : new Version(v.Major, v.Minor, Math.Max(v.Build, 0));

    // Atualizacao com um clique: baixa o .exe novo, confere o SHA-256 e troca o arquivo.
    async Task AtualizarAppAsync()
    {
        bool podeAtualizarSozinho = novaVersaoExe != null
            && novaVersaoDigest != null
            && novaVersaoDigest.StartsWith("sha256:", StringComparison.OrdinalIgnoreCase);
#if DEBUG
        podeAtualizarSozinho = false; // rodando pelo "dotnet run": so abre a pagina
#endif
        if (!podeAtualizarSozinho)
        {
            AbrirNoNavegador(novaVersaoPagina);
            return;
        }
        if (processo != null)
        {
            Status("espere o download atual terminar para atualizar.", Visual.Aviso);
            return;
        }

        var resposta = MessageBox.Show(this,
            $"atualizar o baixaê para a {novaVersaoTag}?\n\no app vai baixar a nova versão do repositório oficial no GitHub, conferir o arquivo e reiniciar sozinho.",
            "baixaê", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
        if (resposta != DialogResult.Yes) return;

        string exe = Environment.ProcessPath;
        string novo = exe + ".new";
        string velho = CaminhoVersaoAntiga(exe);

        BloquearTela(true);
        botaoBaixar.Enabled = false;
        try
        {
            await BaixarArquivoAsync(novaVersaoExe, novo, "a nova versão");

            // Confere se o arquivo e exatamente o publicado no GitHub
            string hash;
            using (var arquivo = File.OpenRead(novo))
                hash = Convert.ToHexString(await SHA256.HashDataAsync(arquivo)).ToLowerInvariant();

            if (hash != novaVersaoDigest.Substring(7).ToLowerInvariant())
            {
                File.Delete(novo);
                throw new Exception("o arquivo baixado não confere com o do GitHub. nada foi alterado.");
            }

            // O Windows nao deixa apagar um .exe aberto, mas deixa renomear.
            if (File.Exists(velho)) File.Delete(velho);
            File.Move(exe, velho);
            File.Move(novo, exe);

            Process.Start(new ProcessStartInfo(exe) { UseShellExecute = true });
            Application.Exit();
        }
        catch (Exception ex)
        {
            try { if (!File.Exists(exe) && File.Exists(velho)) File.Move(velho, exe); } catch { }
            DefinirProgresso(0);
            Status("não consegui atualizar: " + ex.Message, Visual.Erro);
            BloquearTela(false);
            botaoBaixar.Enabled = true;
        }
    }

    static string CaminhoVersaoAntiga(string exe) =>
        Path.Combine(Path.GetDirectoryName(exe) ?? "", Path.GetFileNameWithoutExtension(exe) + ".old.exe");

    // Depois de uma atualizacao, apaga a versao antiga que ficou para tras.
    static void ApagarVersaoAntiga()
    {
        try
        {
            string velho = CaminhoVersaoAntiga(Environment.ProcessPath);
            if (File.Exists(velho)) File.Delete(velho);
        }
        catch { /* ainda em uso: tenta de novo na proxima vez */ }
    }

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
        if (!File.Exists(CaminhoYtDlp)) { Status("yt-dlp não encontrado. feche e abra o app para instalar.", Visual.Erro); return; }
        if (tipo == "audio" && !temFfmpeg) { Status("para mp3 é preciso o ffmpeg. feche e abra o app para instalar.", Visual.Aviso); return; }

        var argumentos = MontarArgumentos();

        // Trecho (opcional)
        string inicio = campoInicio.Text.Trim();
        string fim = campoFim.Text.Trim();
        bool temTrecho = inicio != "" || fim != "";

        if (temTrecho)
        {
            if (!temFfmpeg) { Status("para baixar um trecho é preciso o ffmpeg.", Visual.Aviso); return; }
            if (inicio == "") inicio = "0";      // sem início = desde o começo
            if (fim == "") fim = "inf";          // sem fim = até o final
            argumentos.Add("--download-sections");
            argumentos.Add("*" + inicio + "-" + fim);
            argumentos.Add("--force-keyframes-at-cuts");   // corte exato no segundo
        }
        argumentos.Add("--no-playlist");
        argumentos.Add("--newline");
        argumentos.Add("-o");
        // No video, a resolucao entra no nome (ex.: "Musica (720p).mp4").
        string sufixo = temTrecho ? " [trecho " + inicio.Replace(":", ".") + " a " + (fim == "inf" ? "fim" : fim.Replace(":", ".")) + "]" : "";
        string modeloNome = tipo == "video" ? "%(title)s" + sufixo + " (%(height)sp).%(ext)s" : "%(title)s" + sufixo + ".%(ext)s";
        argumentos.Add(Path.Combine(pastaDownloads, modeloNome));
        if (File.Exists(FfmpegProprio))
        {
            argumentos.Add("--ffmpeg-location");
            argumentos.Add(pastaApp);
        }
        if (File.Exists(DenoProprio))
        {
            argumentos.Add("--js-runtimes");
            argumentos.Add("deno:" + DenoProprio);
        }
        argumentos.Add(link);

        await RodarYtDlpAsync(argumentos, "lendo o link...", null);
    }

    // Traduz as escolhas (botões + modo avançado) em opções do yt-dlp.
    List<string> MontarArgumentos()
    {
        // ---------- ÁUDIO ----------
        if (tipo == "audio")
        {
            string q = qualidade switch { "alta" => "0", "media" => "5", _ => "9" };
            string formatoAudio = config.FormatoAudio;

            // "original": só extrai o áudio, sem converter
            if (formatoAudio == "original")
                return new List<string> { "-f", "ba/b", "-x" };

            var argsAudio = new List<string> { "-f", "ba/b", "-x", "--audio-format", formatoAudio };

            // flac e wav não têm "qualidade": são sem perda
            if (formatoAudio != "flac" && formatoAudio != "wav")
            {
                argsAudio.Add("--audio-quality");
                argsAudio.Add(q);
            }
            return argsAudio;
        }

        // ---------- VÍDEO ----------
        // Limite de altura: o do modo avançado ou o dos botões
        string limite = config.Resolucao != ""
            ? config.Resolucao
            : qualidade switch { "media" => "720", "baixa" => "360", _ => "" };
        string filtro = limite == "" ? "" : "[height<=" + limite + "]";

        if (!temFfmpeg)
            return new List<string> { "-f", "b" + filtro + "/b" };

        // webm só aceita certos formatos: pede as versões webm do vídeo e do áudio
        bool webm = config.FormatoVideo == "webm" && !config.Compatibilidade;
        string video = webm ? "bv*[ext=webm]" : "bv*";
        string audio = webm ? "ba[ext=webm]" : "ba";

        var argsVideo = new List<string>
        {
            "-f", video + filtro + "+" + audio + "/b" + filtro + "/b",
            "--merge-output-format", webm ? "webm" : (config.FormatoVideo == "mkv" ? "mkv" : "mp4")
        };

        // Máxima compatibilidade: prefere H.264 + AAC, que abre em qualquer lugar
        if (config.Compatibilidade)
        {
            argsVideo.Add("-S");
            argsVideo.Add("vcodec:h264,acodec:aac");
        }
        return argsVideo;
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
        processo.ErrorDataReceived += (s, e) => AoReceberLinha(e.Data);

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
            partes.Add(config.FormatoAudio != "mp3" ? config.FormatoAudio : qualidade switch { "alta" => "mp3 ~245 kbps", "media" => "mp3 ~130 kbps", _ => "mp3 ~65 kbps" });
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
            Status("✓ pronto" + detalhes + Environment.NewLine + "salvo em " + pastaDownloads, Visual.Ok);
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
