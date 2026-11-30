namespace BenchProbability.Models;

/// <summary>
/// Reporte completo de un cálculo de distribución, listo para mostrarse
/// paso a paso en el panel educativo de cada pestaña.
/// </summary>
public sealed class DistributionReport
{
    /// <summary>Nombre de la distribución en español.</summary>
    public string DistributionName { get; init; } = string.Empty;

    /// <summary>Fórmula teórica en texto matemático Unicode.</summary>
    public string TheoreticalFormula { get; init; } = string.Empty;

    /// <summary>Despeje de datos faltantes (vacío cuando no hubo nada que despejar).</summary>
    public List<string> Derivation { get; } = new();

    /// <summary>Sustitución explícita con los valores ingresados por el usuario.</summary>
    public string Substitution { get; init; } = string.Empty;

    /// <summary>Probabilidades calculadas.</summary>
    public List<ProbabilityResult> Probabilities { get; } = new();

    /// <summary>Parámetros estadísticos teóricos.</summary>
    public List<ParameterResult> Parameters { get; } = new();

    /// <summary>Notas o pasos intermedios adicionales (por ejemplo, estandarización).</summary>
    public List<string> Notes { get; } = new();
}
