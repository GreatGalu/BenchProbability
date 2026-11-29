namespace BenchProbability.Models;

/// <summary>
/// Resultado del cálculo de un intervalo [a, b] para la distribución normal.
/// </summary>
public sealed class NormalIntervalResult
{
    /// <summary>Límite inferior del intervalo.</summary>
    public double A { get; init; }

    /// <summary>Límite superior del intervalo.</summary>
    public double B { get; init; }

    /// <summary>Estandarización del límite inferior, Z₁ = (a − μ) / σ.</summary>
    public double Z1 { get; init; }

    /// <summary>Estandarización del límite superior, Z₂ = (b − μ) / σ.</summary>
    public double Z2 { get; init; }

    /// <summary>Área acumulada Φ(Z₁).</summary>
    public double PhiZ1 { get; init; }

    /// <summary>Área acumulada Φ(Z₂).</summary>
    public double PhiZ2 { get; init; }

    /// <summary>Probabilidad P(a ≤ X ≤ b) = Φ(Z₂) − Φ(Z₁).</summary>
    public double Probability { get; init; }
}
