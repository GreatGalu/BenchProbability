using BenchProbability.Models;

namespace BenchProbability.Services;

/// <summary>
/// Cálculos de la distribución normal N(μ, σ²): densidad, acumuladas e intervalos [a, b].
/// </summary>
public sealed class NormalDistributionService
{
    /// <summary>Densidad f(x) de la normal N(μ, σ).</summary>
    public double Density(double x, double mu, double sigma)
    {
        ValidateSigma(sigma);
        double z = (x - mu) / sigma;
        return MathHelperService.StandardNormalPdf(z) / sigma;
    }

    /// <summary>Probabilidad acumulada P(X ≤ x).</summary>
    public double CumulativeLeft(double x, double mu, double sigma)
    {
        ValidateSigma(sigma);
        return MathHelperService.StandardNormalCdf((x - mu) / sigma);
    }

    /// <summary>Probabilidad de cola derecha P(X ≥ x).</summary>
    public double CumulativeRight(double x, double mu, double sigma)
    {
        return 1.0 - CumulativeLeft(x, mu, sigma);
    }

    /// <summary>Calcula P(a ≤ X ≤ b) con su estandarización completa.</summary>
    public NormalIntervalResult CalculateInterval(double a, double b, double mu, double sigma)
    {
        ValidateSigma(sigma);
        if (a > b)
        {
            throw new ArgumentException("En el intervalo [a, b], a debe ser menor o igual que b.");
        }

        double z1 = (a - mu) / sigma;
        double z2 = (b - mu) / sigma;
        double phi1 = MathHelperService.StandardNormalCdf(z1);
        double phi2 = MathHelperService.StandardNormalCdf(z2);

        return new NormalIntervalResult
        {
            A = a,
            B = b,
            Z1 = z1,
            Z2 = z2,
            PhiZ1 = phi1,
            PhiZ2 = phi2,
            Probability = phi2 - phi1
        };
    }

    /// <summary>
    /// Construye el reporte paso a paso para un punto x (densidad y acumuladas).
    /// </summary>
    public DistributionReport BuildPointReport(double x, double mu, double sigma)
    {
        ValidateSigma(sigma);

        var report = new DistributionReport
        {
            DistributionName = "Distribución Normal N(μ, σ²)",
            TheoreticalFormula = "f(x) = (1 / (σ√(2π))) · e^(−(x − μ)² / (2σ²))\n" +
                                 "Z = (x − μ) / σ        Φ(z) = P(Z ≤ z)",
            Substitution = $"μ = {Fmt(mu)},  σ = {Fmt(sigma)},  x = {Fmt(x)}\n" +
                           $"Z = ({Fmt(x)} − {Fmt(mu)}) / {Fmt(sigma)} = {Fmt(Math.Round((x - mu) / sigma, 6))}"
        };

        report.Probabilities.Add(new ProbabilityResult { Label = "f(x)", Value = Density(x, mu, sigma) });
        report.Probabilities.Add(new ProbabilityResult { Label = "P(X ≤ x)", Value = CumulativeLeft(x, mu, sigma) });
        report.Probabilities.Add(new ProbabilityResult { Label = "P(X ≥ x)", Value = CumulativeRight(x, mu, sigma) });

        report.Parameters.Add(new ParameterResult { Name = "Media (μ)", Value = mu });
        report.Parameters.Add(new ParameterResult { Name = "Varianza (σ²)", Value = sigma * sigma });
        report.Parameters.Add(new ParameterResult { Name = "Desviación estándar (σ)", Value = sigma });

        return report;
    }

    /// <summary>
    /// Construye el reporte paso a paso para una lista de intervalos [a, b].
    /// </summary>
    public DistributionReport BuildIntervalReport(IEnumerable<(double A, double B)> intervals, double mu, double sigma)
    {
        ValidateSigma(sigma);

        var report = new DistributionReport
        {
            DistributionName = "Distribución Normal — intervalos [a, b]",
            TheoreticalFormula = "Z₁ = (a − μ) / σ,   Z₂ = (b − μ) / σ\n" +
                                 "P(a ≤ X ≤ b) = Φ(Z₂) − Φ(Z₁)",
            Substitution = $"μ = {Fmt(mu)},  σ = {Fmt(sigma)}"
        };

        foreach (var (a, b) in intervals)
        {
            var result = CalculateInterval(a, b, mu, sigma);
            report.Notes.Add(
                $"[{Fmt(a)}, {Fmt(b)}]:  Z₁ = {Fmt(Math.Round(result.Z1, 6))},  Z₂ = {Fmt(Math.Round(result.Z2, 6))},  " +
                $"Φ(Z₁) = {Fmt(Math.Round(result.PhiZ1, 6))},  Φ(Z₂) = {Fmt(Math.Round(result.PhiZ2, 6))}  →  " +
                $"P = {Fmt(Math.Round(result.Probability, 6))}");
            report.Probabilities.Add(new ProbabilityResult
            {
                Label = $"P({Fmt(a)} ≤ X ≤ {Fmt(b)})",
                Value = result.Probability
            });
        }

        report.Parameters.Add(new ParameterResult { Name = "Media (μ)", Value = mu });
        report.Parameters.Add(new ParameterResult { Name = "Varianza (σ²)", Value = sigma * sigma });
        report.Parameters.Add(new ParameterResult { Name = "Desviación estándar (σ)", Value = sigma });

        return report;
    }

    private static void ValidateSigma(double sigma)
    {
        if (sigma <= 0)
        {
            throw new ArgumentException("La desviación estándar σ debe ser mayor que cero.");
        }
    }

    private static string Fmt(double value)
    {
        return value.ToString("0.######", System.Globalization.CultureInfo.InvariantCulture);
    }
}
