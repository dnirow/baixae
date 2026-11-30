# Baixador Simples

Programa para Windows que baixa vídeos e músicas da internet de um jeito fácil: **cole o link, escolha o formato e clique em Baixar.**

Funciona com YouTube e com centenas de outros sites. Por trás, quem faz o download é o [yt-dlp](https://github.com/yt-dlp/yt-dlp).

## O que ele faz

- Baixa **vídeo (MP4)** ou só o **áudio (MP3)**
- Três qualidades: **Alta**, **Média** e **Baixa**
- Botão **Colar** para colar o link com um clique
- Mostra o progresso do download
- Salva tudo em `Downloads\Baixador Simples`

## Como usar

**1. Baixe o programa**
Clique em [Releases](../../releases) e baixe o arquivo `BaixadorSimples.exe`.

**2. Instale dois programas de apoio (só na primeira vez)**
Clique com o botão direito no menu Iniciar, abra o **Terminal** e cole estes dois comandos, um de cada vez, apertando Enter:

```
winget install --id Gyan.FFmpeg
```
```
winget install DenoLand.Deno
```

**3. Abra o `BaixadorSimples.exe`**
Se aparecer a mensagem *"O Windows protegeu o computador"*, clique em **Mais informações** e depois em **Executar assim mesmo**. Isso é normal em programas pessoais.

**4. Baixe o que quiser**
Cole o link, escolha o formato e a qualidade e clique em **Baixar**.

## Precisa de

- Windows 10 ou 11
- Internet

## Para desenvolvedores

Feito em C# (.NET 10, Windows Forms). Para rodar o código: `dotnet run`. Para gerar o `.exe`:

```
dotnet publish -c Release -r win-x64 -p:PublishSingleFile=true --self-contained true -p:EnableCompressionInSingleFile=true
```

## Uso responsável

Baixe apenas o que você tem direito de baixar.
