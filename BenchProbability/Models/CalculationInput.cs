namespace BenchProbability.Models;

/// <summary>
/// Datos que el usuario escribió en una pestaña. Cada campo puede estar vacío (null);
/// los campos vacíos son las incógnitas que el solver intenta despejar.
/// </summary>
public sealed class CalculationInput
{
    /// <summary>Clave de distribución: normal, chiSquare, fisher, binomial, hypergeometric o poisson.</summary>
    public string Distribution { get; set; } = string.Empty;

    // Normal y parámetros generales
    public double? Mu { get; set; }
    public double? Sigma { get; set; }
    public double? X { get; set; }
    public double? Probability { get; set; }
    public double? ZValue { get; set; }
    public double? RefMin { get; set; }
    public double? RefMax { get; set; }
    public List<(double A, double B)> Intervals { get; set; } = new();

    // Chi-Cuadrada y F
    public int? Degrees { get; set; }
    public int? DegreesOne { get; set; }
    public int? DegreesTwo { get; set; }
    public int? SampleSize { get; set; }
    public double? SampleVariance { get; set; }
    public double? ReferenceVariance { get; set; }
    public double? VarianceOne { get; set; }
    public double? VarianceTwo { get; set; }

    // Discretas
    public int? Trials { get; set; }
    public double? P { get; set; }
    public int? K { get; set; }
    public int? Population { get; set; }
    public int? Successes { get; set; }
    public int? Sample { get; set; }
    public double? Lambda { get; set; }
}
