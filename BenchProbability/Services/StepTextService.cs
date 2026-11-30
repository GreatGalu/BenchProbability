using System.Text;
using BenchProbability.Models;

namespace BenchProbability.Services;

/// <summary>
/// Convierte un reporte en texto monoespaciado con las cuatro secciones del desarrollo:
/// fórmula, despeje, sustitución y resultados. Lo usan el RichTextBox y la hoja de Excel.
/// </summary>
public static class StepTextService
{
    private const int LabelWidth = 34;

    /// <summary>Texto completo del desarrollo paso a paso.</summary>
    public static string Render(DistributionReport report)
    {
        var sb = new StringBuilder();

        sb.AppendLine($"═══ {report.DistributionName} ═══");
        sb.AppendLine();

        sb.AppendLine("1. FÓRMULA TEÓRICA");
        sb.AppendLine(report.TheoreticalFormula);
        sb.AppendLine();

        if (report.Derivation.Count > 0)
        {
            sb.AppendLine("2. DESPEJE (datos faltantes)");
            foreach (string step in report.Derivation)
            {
                sb.AppendLine("   " + step);
            }
            sb.AppendLine();
        }

        sb.AppendLine("3. SUSTITUCIÓN");
        sb.AppendLine(report.Substitution);
        sb.AppendLine();

        if (report.Notes.Count > 0)
        {
            sb.AppendLine("   Pasos intermedios:");
            foreach (string note in report.Notes)
            {
                sb.AppendLine("   " + note);
            }
            sb.AppendLine();
        }

        sb.AppendLine("4. RESULTADOS DE PROBABILIDAD");
        foreach (var result in report.Probabilities)
        {
            sb.AppendLine(
                $"   {result.Label.PadRight(LabelWidth)} = {ReportFormatService.Probability(result.Value)}" +
                $"   ({ReportFormatService.Percent(result.Value)})");
        }
        sb.AppendLine();

        sb.AppendLine("5. PARÁMETROS ESTADÍSTICOS");
        foreach (var parameter in report.Parameters)
        {
            string valueText = parameter.Value.HasValue
                ? ReportFormatService.Probability(parameter.Value.Value)
                : (parameter.Note ?? "No definida");

            if (parameter.Value.HasValue && parameter.Note is not null)
            {
                valueText += "  " + parameter.Note;
            }

            sb.AppendLine($"   {parameter.Name.PadRight(LabelWidth)} = {valueText}");
        }

        return sb.ToString();
    }
}
