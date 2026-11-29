using BenchProbability.Models;

namespace BenchProbability.Services;

/// <summary>
/// Cálculos de la distribución F de Fisher-Snedecor F(ν₁, ν₂) y del estadístico F = S₁² / S₂².
/// </summary>
public sealed class FisherDistributionService
{
    /// <summary>Calcula el estadístico F = S₁² / S₂².</summary>
    public double ComputeStatistic(double varianceOne, double varianceTwo)
    {
        if (varianceOne < 0 || varianceTwo <= 0)
        {
            throw new ArgumentException("Las varianzas muestrales deben ser positivas (S₂² > 0).");
        }

        return varianceOne / varianceTwo;
    }

    /// <summary>Densidad f(x) de la F(ν₁, ν₂).</summary>
    public double Density(double x, int d1, int d2)
    {
        ValidateDegrees(d1, d2);
        if (x <= 0) return 0.0;

        double a = d1 / 2.0;
        double b = d2 / 2.0;
        double logDensity = a * Math.Log(d1) + b * Math.Log(d2)
                            + (a - 1) * Math.Log(x)
                            - (a + b) * Math.Log(d2 + d1 * x)
                            - (MathHelperService.LogGamma(a) + MathHelperService.LogGamma(b) - MathHelperService.LogGamma(a + b));
        return Math.Exp(logDensity);
    }

    /// <summary>Cola izquierda P(F ≤ x).</summary>
    public double CumulativeLeft(double x, int d1, int d2)
    {
        ValidateDegrees(d1, d2);
        if (x <= 0) return 0.0;

        double t = d1 * x / (d1 * x + d2);
        return MathHelperService.RegularizedIncompleteBeta(t, d1 / 2.0, d2 / 2.0);
    }

    /// <summary>Cola derecha P(F ≥ x).</summary>
    public double CumulativeRight(double x, int d1, int d2)
    {
        return 1.0 - CumulativeLeft(x, d1, d2);
    }

    /// <summary>Construye el reporte paso a paso de la F de Fisher-Snedecor.</summary>
    public DistributionReport BuildReport(double x, int d1, int d2)
    {
        ValidateDegrees(d1, d2);

        var report = new DistributionReport
        {
            DistributionName = "Distribución F de Fisher-Snedecor F(ν₁, ν₂)",
            TheoreticalFormula = "f(x) = √((ν₁x)^ν₁ · ν₂^ν₂ / (ν₁x + ν₂)^(ν₁+ν₂)) / (x · B(ν₁/2, ν₂/2)),   x > 0\n" +
                                 "P(F ≤ x) = I_t(ν₁/2, ν₂/2),   t = ν₁x / (ν₁x + ν₂)",
            Substitution = $"ν₁ = {d1},  ν₂ = {d2},  x = {ReportFormatService.Number(x)}"
        };

        report.Probabilities.Add(new ProbabilityResult { Label = "f(x)", Value = Density(x, d1, d2) });
        report.Probabilities.Add(new ProbabilityResult { Label = "P(F ≤ x)", Value = CumulativeLeft(x, d1, d2) });
        report.Probabilities.Add(new ProbabilityResult { Label = "P(F ≥ x)", Value = CumulativeRight(x, d1, d2) });

        // Media: ν₂ / (ν₂ − 2) solo si ν₂ > 2
        report.Parameters.Add(d2 > 2
            ? new ParameterResult { Name = "Media (μ)", Value = d2 / (double)(d2 - 2) }
            : new ParameterResult { Name = "Media (μ)", Value = null, Note = "No definida (requiere ν₂ > 2)" });

        // Varianza: 2ν₂²(ν₁ + ν₂ − 2) / (ν₁(ν₂ − 2)²(ν₂ − 4)) solo si ν₂ > 4
        if (d2 > 4)
        {
            double variance = 2.0 * d2 * d2 * (d1 + d2 - 2) / ((double)d1 * (d2 - 2) * (d2 - 2) * (d2 - 4));
            report.Parameters.Add(new ParameterResult { Name = "Varianza (σ²)", Value = variance });
            report.Parameters.Add(new ParameterResult { Name = "Desviación estándar (σ)", Value = Math.Sqrt(variance) });
        }
        else
        {
            report.Parameters.Add(new ParameterResult { Name = "Varianza (σ²)", Value = null, Note = "No definida (requiere ν₂ > 4)" });
            report.Parameters.Add(new ParameterResult { Name = "Desviación estándar (σ)", Value = null, Note = "No definida (requiere ν₂ > 4)" });
        }

        return report;
    }

    private static void ValidateDegrees(int d1, int d2)
    {
        if (d1 < 1 || d2 < 1)
        {
            throw new ArgumentException("Los grados de libertad ν₁ y ν₂ deben ser enteros mayores o iguales que 1.");
        }
    }
}
