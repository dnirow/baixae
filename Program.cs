namespace BaixadorSimples;

static class Program
{
    // Ponto de entrada: e aqui que o programa comeca.
    [STAThread]
    static void Main()
    {
        Application.SetHighDpiMode(HighDpiMode.SystemAware);
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new JanelaPrincipal());
    }
}
