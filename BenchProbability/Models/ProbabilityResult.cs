namespace BenchProbability.Models;

/// <summary>
/// Resultado de una probabilidad individual (por ejemplo, P(X = k) o P(X ≤ x)).
/// </summary>
public sealed class ProbabilityResult
{
    /// <summary>Etiqueta descriptiva mostrada al usuario, por ejemplo "P(X ≤ k)".</summary>
    public string Label { get; init; } = string.Empty;

    /// <summary>Valor decimal de la probabilidad.</summary>
    public double Value { get; init; }

    /// <summary>Valor expresado como porcentaje (0 a 100).</summary>
    public double Percentage => Value * 100.0;
}
