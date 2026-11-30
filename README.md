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
- Instala sozinho o que precisa, **pedindo permissão**
- **Atualiza com um clique** quando sai versão nova
- Salva tudo em `Downloads\baixae`

> O áudio nunca fica melhor que o original do site. A opção "alta" garante que nada se perca na conversão.

## Como usar

**1. Baixe o programa**
Clique em [Releases](../../releases) e baixe o arquivo `Baixae.exe`.

**2. Abra o `Baixae.exe`**
Se aparecer *"O Windows protegeu o computador"*, clique em **Mais informações** e depois em **Executar assim mesmo**. Isso aparece porque o programa não tem assinatura digital paga, o que é normal em projetos pessoais.

**3. Na primeira vez, clique em "instalar"**
O baixaê precisa de 3 componentes gratuitos e de código aberto: **yt-dlp** (faz os downloads), **ffmpeg** (junta áudio e vídeo e converte para MP3) e **deno** (necessário para o YouTube). Ele mostra o que falta e pede sua permissão antes de baixar. Se você já tiver algum deles instalado, ele usa o seu.

**4. Baixe o que quiser**
Cole o link, escolha o formato e a qualidade e clique em **baixar**.

## Como atualizar

Quando sair uma versão nova, aparece um aviso amarelo no app. Clique em **atualizar agora**: o baixaê baixa a nova versão daqui do GitHub, confere se o arquivo é o original (SHA-256) e reinicia sozinho.

## Privacidade e segurança

- **O código é aberto:** tudo o que o programa faz está nos arquivos deste repositório.
- **O que ele acessa na internet:** o GitHub (para baixar os componentes oficiais, ver se há versão nova e se atualizar) e os sites dos links que você cola.
- **Onde ele guarda os componentes:** em `AppData\Local\baixae`. Para remover tudo, basta apagar essa pasta.
- **O que ele não faz:** não coleta dados, não tem login, não usa os cookies do seu navegador e não envia nada para ninguém.
- **Para conferir o arquivo:** cada `.exe` é compilado pelo próprio GitHub (GitHub Actions) a partir deste código, e a página de Releases mostra o SHA-256 dele.

## Apoie

O baixaê é e sempre será gratuito. Se ele te ajudou e você quiser contribuir com qualquer valor, use o botão **☕ me paga um café** dentro do programa.

## Para desenvolvedores

Feito em C# (.NET 10, Windows Forms). Para rodar o código: `dotnet run`.

Para publicar uma versão nova, crie e envie uma tag; o GitHub Actions compila e publica o `Baixae.exe` sozinho:

```
git tag v1.3.0
git push origin v1.3.0
```

## Licença

[MIT](LICENSE): use, modifique e compartilhe à vontade, mantendo o crédito.

## Uso responsável

Baixe apenas o que você tem direito de baixar.

---

feito por [dnirow](https://github.com/dnirow)
