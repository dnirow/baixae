using System.Text.Json;

namespace Baixae;

// Guarda as preferencias do usuario no arquivo config.json, na pasta do app.
class Configuracao
{
    // O que queremos lembrar
    public string PastaDownloads { get; set; }
    public string Resolucao { get; set; } = "";
    public string FormatoVideo { get; set; } = "mp4";
    public string FormatoAudio { get; set; } = "mp3";
    public bool Compatibilidade { get; set; }
    static string Caminho => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "baixae", "config.json");

    // Le o arquivo. Se nao existir ou estiver com problema, comeca do zero.
    public static Configuracao Carregar()
    {
        try
        {
            if (File.Exists(Caminho))
                return JsonSerializer.Deserialize<Configuracao>(File.ReadAllText(Caminho)) ?? new Configuracao();
        }
        catch { }
        return new Configuracao();
    }

    // Grava o arquivo com as preferencias atuais.
    public void Salvar()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Caminho));
            File.WriteAllText(Caminho, JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
        }
        catch { }
    }
}