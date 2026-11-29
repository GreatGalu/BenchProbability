using BenchProbability.Forms;

namespace BenchProbability;

/// <summary>
/// Punto de entrada de la aplicación BenchProbability.
/// </summary>
internal static class Program
{
    /// <summary>
    /// Inicializa la configuración visual de Windows Forms y abre el formulario principal.
    /// </summary>
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.Run(new MainForm());
    }
}
