# baixaê

Programa para Windows que baixa vídeos e músicas da internet de um jeito fácil: **cole o link, escolha o formato e clique em baixar.**

Funciona com YouTube e com centenas de outros sites. Por trás, quem faz o download é o [yt-dlp](https://github.com/yt-dlp/yt-dlp).

## O que ele faz

- Baixa **vídeo (MP4)** ou só o **áudio (MP3)**
- Três qualidades:

  | | Vídeo | Áudio (MP3) |
  |---|---|---|
  | **alta** | a melhor disponível (até 4K) | ~245 kbps |
  | **média** | até 720p | ~130 kbps |
  | **baixa** | até 360p | ~65 kbps |

- Mostra no final **o que foi baixado** (ex.: `1080p · 93 MB`)
- Botão **colar** e botão **cancelar**
- Avisa quando sai uma **versão nova**
- Salva tudo em `Downloads\baixae`

> O áudio nunca fica melhor que o original do site. A opção "alta" garante que nada se perca na conversão.

## Como usar

**1. Baixe o programa**
Clique em [Releases](../../releases) e baixe o arquivo `Baixae.exe`.

**2. Instale dois programas de apoio (só na primeira vez)**
Clique com o botão direito no menu Iniciar, abra o **Terminal** e cole estes dois comandos, um de cada vez, apertando Enter:

```
winget install --id Gyan.FFmpeg
```
```
winget install DenoLand.Deno
```

**3. Abra o `Baixae.exe`**
Se aparecer *"O Windows protegeu o computador"*, clique em **Mais informações** e depois em **Executar assim mesmo**. Isso aparece porque o programa não tem assinatura digital paga, o que é normal em projetos pessoais.

**4. Baixe o que quiser**
Cole o link, escolha o formato e a qualidade e clique em **baixar**.

## Privacidade e segurança

- **O código é aberto:** tudo o que o programa faz está nos arquivos deste repositório.
- **O que ele acessa na internet:** o GitHub (para baixar o yt-dlp oficial e ver se há versão nova) e os sites dos links que você cola.
- **O que ele não faz:** não coleta dados, não tem login, não usa os cookies do seu navegador e não envia nada para ninguém.
- **Para conferir o arquivo:** cada `.exe` na página de Releases mostra o código SHA-256 dele.

## Apoie

O baixaê é e sempre será gratuito. Se ele te ajudou e você quiser contribuir com qualquer valor, use o botão **☕ me paga um café** dentro do programa.

## Para desenvolvedores

Feito em C# (.NET 10, Windows Forms). Para rodar o código: `dotnet run`. Para gerar o `.exe`:

```
dotnet publish -c Release -r win-x64 -p:PublishSingleFile=true --self-contained true -p:EnableCompressionInSingleFile=true
```

## Licença

[MIT](LICENSE): use, modifique e compartilhe à vontade, mantendo o crédito.

## Uso responsável

Baixe apenas o que você tem direito de baixar.

---

feito por [dnirow](https://github.com/dnirow)
