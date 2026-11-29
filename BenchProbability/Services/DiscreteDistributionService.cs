using BenchProbability.Models;

namespace BenchProbability.Services;

/// <summary>
/// Cálculos de las distribuciones discretas: Binomial, Hipergeométrica y Poisson.
/// Las probabilidades se calculan en escala logarítmica para evitar desbordamiento.
/// </summary>
public sealed class DiscreteDistributionService
{
    // ───────────────────────── BINOMIAL ─────────────────────────

    /// <summary>Probabilidad exacta P(X = k) para X ~ Bin(n, p).</summary>
    public double BinomialPmf(int k, int n, double p)
    {
        ValidateBinomial(n, p);
        if (k < 0 || k > n) return 0.0;

        // Casos límite de p para evitar log(0)
        if (p == 0.0) return k == 0 ? 1.0 : 0.0;
        if (p == 1.0) return k == n ? 1.0 : 0.0;

        double logPmf = MathHelperService.LogBinomialCoefficient(n, k)
                        + k * Math.Log(p)
                        + (n - k) * Math.Log(1.0 - p);
        return Math.Exp(logPmf);
    }

    /// <summary>Acumulada izquierda P(X ≤ k).</summary>
    public double BinomialCumulativeLeft(int k, int n, double p)
    {
        ValidateBinomial(n, p);
        double sum = 0.0;
        for (int i = 0; i <= Math.Min(k, n); i++)
        {
            sum += BinomialPmf(i, n, p);
        }
        return Math.Min(sum, 1.0);
    }

    /// <summary>Acumulada derecha P(X ≥ k).</summary>
    public double BinomialCumulativeRight(int k, int n, double p)
    {
        ValidateBinomial(n, p);
        double sum = 0.0;
        for (int i = Math.Max(k, 0); i <= n; i++)
        {
            sum += BinomialPmf(i, n, p);
        }
        return Math.Min(sum, 1.0);
    }

    /// <summary>Construye el reporte paso a paso de la Binomial.</summary>
    public DistributionReport BuildBinomialReport(int k, int n, double p)
    {
        ValidateBinomial(n, p);
        double q = 1.0 - p;

        var report = new DistributionReport
        {
            DistributionName = "Distribución Binomial Bin(n, p)",
            TheoreticalFormula = "P(X = k) = C(n, k) · p^k · (1 − p)^(n − k)\n" +
                                 "C(n, k) = n! / (k! · (n − k)!)",
            Substitution = $"n = {n},  p = {ReportFormatService.Number(p)},  k = {k}\n" +
                           $"P(X = {k}) = C({n}, {k}) · {ReportFormatService.Number(p)}^{k} · " +
                           $"{ReportFormatService.Number(q)}^{n - k}"
        };

        report.Probabilities.Add(new ProbabilityResult { Label = $"P(X = {k})", Value = BinomialPmf(k, n, p) });
        report.Probabilities.Add(new ProbabilityResult { Label = $"P(X ≤ {k})", Value = BinomialCumulativeLeft(k, n, p) });
        report.Probabilities.Add(new ProbabilityResult { Label = $"P(X ≥ {k})", Value = BinomialCumulativeRight(k, n, p) });

        double mean = n * p;
        double variance = n * p * q;
        report.Parameters.Add(new ParameterResult { Name = "Media (μ = np)", Value = mean });
        report.Parameters.Add(new ParameterResult { Name = "Varianza (σ² = np(1 − p))", Value = variance });
        report.Parameters.Add(new ParameterResult { Name = "Desviación estándar (σ)", Value = Math.Sqrt(variance) });

        return report;
    }

    // ───────────────────────── HIPERGEOMÉTRICA ─────────────────────────

    /// <summary>
    /// Rango válido de k: max(0, n − (N − K)) ≤ k ≤ min(n, K).
    /// </summary>
    public (int Min, int Max) HypergeometricRange(int bigN, int bigK, int n)
    {
        return (Math.Max(0, n - (bigN - bigK)), Math.Min(n, bigK));
    }

    /// <summary>Valida los parámetros hipergeométricos y el rango de k.</summary>
    public void ValidateHypergeometric(int bigN, int bigK, int n, int k)
    {
        if (bigN < 1) throw new ArgumentException("El tamaño de la población N debe ser mayor o igual que 1.");
        if (bigK < 0 || bigK > bigN) throw new ArgumentException("K debe cumplir 0 ≤ K ≤ N.");
        if (n < 0 || n > bigN) throw new ArgumentException("El tamaño de muestra n debe cumplir 0 ≤ n ≤ N.");

        var (min, max) = HypergeometricRange(bigN, bigK, n);
        if (k < min || k > max)
        {
            throw new ArgumentException(
                $"k = {k} está fuera del rango válido: máx(0, n − (N − K)) ≤ k ≤ mín(n, K), " +
                $"es decir {min} ≤ k ≤ {max}.");
        }
    }

    /// <summary>Probabilidad exacta P(X = k) para la hipergeométrica.</summary>
    public double HypergeometricPmf(int k, int bigN, int bigK, int n)
    {
        ValidateHypergeometric(bigN, bigK, n, k);

        double logPmf = MathHelperService.LogBinomialCoefficient(bigK, k)
                        + MathHelperService.LogBinomialCoefficient(bigN - bigK, n - k)
                        - MathHelperService.LogBinomialCoefficient(bigN, n);
        return Math.Exp(logPmf);
    }

    /// <summary>Construye el reporte paso a paso de la hipergeométrica.</summary>
    public DistributionReport BuildHypergeometricReport(int k, int bigN, int bigK, int n)
    {
        ValidateHypergeometric(bigN, bigK, n, k);
        var (min, max) = HypergeometricRange(bigN, bigK, n);

        var report = new DistributionReport
        {
            DistributionName = "Distribución Hipergeométrica H(N, K, n)",
            TheoreticalFormula = "P(X = k) = C(K, k) · C(N − K, n − k) / C(N, n)\n" +
                                 "Rango válido: máx(0, n − (N − K)) ≤ k ≤ mín(n, K)",
            Substitution = $"N = {bigN},  K = {bigK},  n = {n},  k = {k}\n" +
                           $"Rango válido: {min} ≤ k ≤ {max}\n" +
                           $"P(X = {k}) = C({bigK}, {k}) · C({bigN - bigK}, {n - k}) / C({bigN}, {n})"
        };

        // Acumuladas sumando sobre el rango válido
        double left = 0.0;
        for (int i = min; i <= Math.Min(k, max); i++)
        {
            left += HypergeometricPmf(i, bigN, bigK, n);
        }

        double right = 0.0;
        for (int i = Math.Max(k, min); i <= max; i++)
        {
            right += HypergeometricPmf(i, bigN, bigK, n);
        }

        report.Probabilities.Add(new ProbabilityResult { Label = $"P(X = {k})", Value = HypergeometricPmf(k, bigN, bigK, n) });
        report.Probabilities.Add(new ProbabilityResult { Label = $"P(X ≤ {k})", Value = Math.Min(left, 1.0) });
        report.Probabilities.Add(new ProbabilityResult { Label = $"P(X ≥ {k})", Value = Math.Min(right, 1.0) });

        double p = (double)bigK / bigN;
        double mean = n * p;
        double variance = n * p * (1 - p) * (bigN - n) / (double)(bigN - 1);
        report.Parameters.Add(new ParameterResult { Name = "Media (μ = n·K/N)", Value = mean });
        report.Parameters.Add(new ParameterResult { Name = "Varianza (σ²)", Value = variance });
        report.Parameters.Add(new ParameterResult { Name = "Desviación estándar (σ)", Value = Math.Sqrt(variance) });

        return report;
    }

    // ───────────────────────── POISSON ─────────────────────────

    /// <summary>Probabilidad exacta P(X = k) para X ~ Poisson(λ).</summary>
    public double PoissonPmf(int k, double lambda)
    {
        ValidateLambda(lambda);
        if (k < 0) return 0.0;
        if (lambda == 0.0) return k == 0 ? 1.0 : 0.0;

        double logPmf = -lambda + k * Math.Log(lambda) - MathHelperService.LogFactorial(k);
        return Math.Exp(logPmf);
    }

    /// <summary>Acumulada izquierda P(X ≤ k).</summary>
    public double PoissonCumulativeLeft(int k, double lambda)
    {
        ValidateLambda(lambda);
        double sum = 0.0;
        for (int i = 0; i <= k; i++)
        {
            sum += PoissonPmf(i, lambda);
        }
        return Math.Min(sum, 1.0);
    }

    /// <summary>Acumulada derecha P(X ≥ k) = 1 − P(X ≤ k − 1).</summary>
    public double PoissonCumulativeRight(int k, double lambda)
    {
        if (k <= 0) return 1.0;
        return Math.Max(0.0, 1.0 - PoissonCumulativeLeft(k - 1, lambda));
    }

    /// <summary>Construye el reporte paso a paso de Poisson.</summary>
    public DistributionReport BuildPoissonReport(int k, double lambda)
    {
        ValidateLambda(lambda);

        var report = new DistributionReport
        {
            DistributionName = "Distribución de Poisson Pois(λ)",
            TheoreticalFormula = "P(X = k) = e^(−λ) · λ^k / k!,   k = 0, 1, 2, …",
            Substitution = $"λ = {ReportFormatService.Number(lambda)},  k = {k}\n" +
                           $"P(X = {k}) = e^(−{ReportFormatService.Number(lambda)}) · " +
                           $"{ReportFormatService.Number(lambda)}^{k} / {k}!"
        };

        report.Probabilities.Add(new ProbabilityResult { Label = $"P(X = {k})", Value = PoissonPmf(k, lambda) });
        report.Probabilities.Add(new ProbabilityResult { Label = $"P(X ≤ {k})", Value = PoissonCumulativeLeft(k, lambda) });
        report.Probabilities.Add(new ProbabilityResult { Label = $"P(X ≥ {k})", Value = PoissonCumulativeRight(k, lambda) });

        report.Parameters.Add(new ParameterResult { Name = "Media (μ = λ)", Value = lambda });
        report.Parameters.Add(new ParameterResult { Name = "Varianza (σ² = λ)", Value = lambda });
        report.Parameters.Add(new ParameterResult { Name = "Desviación estándar (σ = √λ)", Value = Math.Sqrt(lambda) });

        return report;
    }

    // ───────────────────────── VALIDACIONES ─────────────────────────

    private static void ValidateBinomial(int n, double p)
    {
        if (n < 0) throw new ArgumentException("El número de ensayos n debe ser mayor o igual que 0.");
        if (p < 0 || p > 1) throw new ArgumentException("La probabilidad p debe cumplir 0 ≤ p ≤ 1.");
    }

    private static void ValidateLambda(double lambda)
    {
        if (lambda < 0) throw new ArgumentException("El parámetro λ debe ser mayor o igual que 0.");
    }
}
