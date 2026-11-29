using BenchProbability.Models;

namespace BenchProbability.Services;

/// <summary>
/// Cálculos de la distribución Chi-Cuadrada χ²(ν) y del estadístico χ² = (n − 1)S² / σ₀².
/// </summary>
public sealed class ChiSquareDistributionService
{
    /// <summary>
    /// Calcula el estadístico χ² = (n − 1)·S² / σ₀².
    /// </summary>
    public double ComputeStatistic(int n, double sampleVariance, double referenceVariance)
    {
        if (n < 2)
        {
            throw new ArgumentException("Para el estadístico χ² se requiere un tamaño de muestra n ≥ 2.");
        }

        if (sampleVariance < 0)
        {
            throw new ArgumentException("La varianza muestral S² no puede ser negativa.");
        }

        if (referenceVariance <= 0)
        {
            throw new ArgumentException("La varianza de referencia σ₀² debe ser mayor que cero.");
        }

        return (n - 1) * sampleVariance / referenceVariance;
    }

    /// <summary>Densidad f(x) de la Chi-Cuadrada con ν grados de libertad.</summary>
    public double Density(double x, int degrees)
    {
        ValidateDegrees(degrees);
        if (x < 0) return 0.0;
        if (x == 0)
        {
            // Caso límite: solo finito cuando ν = 2 (f(0) = 1/2) y ν = 1 diverge.
            if (degrees == 2) return 0.5;
            return degrees < 2 ? double.PositiveInfinity : 0.0;
        }

        double k = degrees / 2.0;
        double logDensity = (k - 1) * Math.Log(x) - x / 2.0 - k * Math.Log(2.0) - MathHelperService.LogGamma(k);
        return Math.Exp(logDensity);
    }

    /// <summary>Cola izquierda P(χ² ≤ x).</summary>
    public double CumulativeLeft(double x, int degrees)
    {
        ValidateDegrees(degrees);
        return MathHelperService.RegularizedLowerGamma(degrees / 2.0, x / 2.0);
    }

    /// <summary>Cola derecha P(χ² ≥ x).</summary>
    public double CumulativeRight(double x, int degrees)
    {
        return 1.0 - CumulativeLeft(x, degrees);
    }

    /// <summary>Construye el reporte paso a paso de la Chi-Cuadrada.</summary>
    public DistributionReport BuildReport(double x, int degrees)
    {
        ValidateDegrees(degrees);

        double mean = degrees;
        double variance = 2.0 * degrees;
        double mode = Math.Max(degrees - 2, 0);

        var report = new DistributionReport
        {
            DistributionName = "Distribución Chi-Cuadrada χ²(ν)",
            TheoreticalFormula = "f(x) = x^(ν/2 − 1) · e^(−x/2) / (2^(ν/2) · Γ(ν/2)),   x > 0\n" +
                                 "P(χ² ≤ x) = P(ν/2, x/2)   (Gamma incompleta regularizada)",
            Substitution = $"ν = {degrees},  x = {ReportFormatService.Number(x)}"
        };

        report.Probabilities.Add(new ProbabilityResult { Label = "f(x)", Value = Density(x, degrees) });
        report.Probabilities.Add(new ProbabilityResult { Label = "P(χ² ≤ x)", Value = CumulativeLeft(x, degrees) });
        report.Probabilities.Add(new ProbabilityResult { Label = "P(χ² ≥ x)", Value = CumulativeRight(x, degrees) });

        report.Parameters.Add(new ParameterResult { Name = "Media (μ = ν)", Value = mean });
        report.Parameters.Add(new ParameterResult { Name = "Varianza (σ² = 2ν)", Value = variance });
        report.Parameters.Add(new ParameterResult { Name = "Desviación estándar (σ = √(2ν))", Value = Math.Sqrt(variance) });
        report.Parameters.Add(new ParameterResult { Name = "Moda = máx(ν − 2, 0)", Value = mode });

        return report;
    }

    private static void ValidateDegrees(int degrees)
    {
        if (degrees < 1)
        {
            throw new ArgumentException("Los grados de libertad ν deben ser un entero mayor o igual que 1.");
        }
    }
}
