# Baixador Simples

Um programa para Windows, feito em **C# com Windows Forms**, que facilita o uso do [yt-dlp](https://github.com/yt-dlp/yt-dlp): cole o link, escolha o formato e a qualidade e clique em **Baixar**.

Projeto pessoal de estudo. O download em si é feito pelo yt-dlp; este projeto cria a interface gráfica em cima dele.

## Funcionalidades

- Vídeo (MP4) ou somente áudio (MP3)
- Três níveis de qualidade: alta, média (até 720p) e baixa
- Barra de progresso com porcentagem e velocidade
- Baixa o yt-dlp oficial automaticamente na primeira execução
- Avisa quando falta alguma dependência
- Arquivos salvos em `Downloads\Baixador Simples`

## Requisitos

- Windows 10 ou 11
- [ffmpeg](https://ffmpeg.org/) (MP3 e vídeo em alta qualidade): `winget install --id Gyan.FFmpeg`
- [Deno](https://deno.com/) (exigido pelo yt-dlp para o YouTube): `winget install DenoLand.Deno`

## Como usar

Baixe o `BaixadorSimples.exe` na aba **Releases** e execute.

## Como compilar

Com o [.NET SDK 10](https://dotnet.microsoft.com/) instalado:

```
dotnet run
```

Para gerar o executável:

```
dotnet publish -c Release -r win-x64 -p:PublishSingleFile=true --self-contained true -p:EnableCompressionInSingleFile=true
```

## Como funciona

- `Program.cs`: ponto de entrada, abre a janela.
- `JanelaPrincipal.cs`: a janela (montagem da tela) e a lógica (monta os argumentos do yt-dlp, roda o processo sem janela, lê a saída e atualiza a barra de progresso).

## Uso responsável

Baixe apenas conteúdos que você tem direito de baixar e respeite os termos de uso de cada plataforma.
