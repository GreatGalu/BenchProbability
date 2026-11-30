using BenchProbability.Models;

namespace BenchProbability.Services;

/// <summary>
/// Despeja datos faltantes de las distribuciones continuas (Normal, Chi-Cuadrada y F).
/// Registra cada paso en español para el panel de desarrollo.
/// </summary>
public sealed class MissingValueSolverService
{
    private readonly InverseSolverService _inverse = new();
    private readonly ChiSquareDistributionService _chiSquare = new();
    private readonly FisherDistributionService _fisher = new();

    /// <summary>
    /// Despeja μ, σ, x o Z de la normal a partir de los datos disponibles.
    /// Si solo se dan μ y σ, devuelve los valores base para la regla empírica.
    /// </summary>
    public SolveOutcome SolveNormal(CalculationInput input)
    {
        var outcome = new SolveOutcome();
        double? mu = input.Mu;
        double? sigma = input.Sigma;
        double? x = input.X;
        double? z = input.ZValue;

        if (sigma.HasValue && sigma.Value <= 0)
        {
            throw new ArgumentException("La desviación estándar σ debe ser mayor que cero.");
        }

        // Caso sin x, sin Z y sin P: solo μ y σ (se usará la regla empírica).
        if (!x.HasValue && !z.HasValue && !input.Probability.HasValue)
        {
            if (!mu.HasValue || !sigma.HasValue)
            {
                throw new ArgumentException("Ingrese μ y σ, o bien x junto con Z o P(X ≤ x).");
            }

            outcome.Values["mu"] = mu.Value;
            outcome.Values["sigma"] = sigma.Value;
            outcome.Steps.Add($"σ² = σ · σ = {F(sigma.Value)} · {F(sigma.Value)} = {F(sigma.Value * sigma.Value)}");
            return outcome;
        }

        if (!z.HasValue && input.Probability.HasValue)
        {
            double p = input.Probability.Value;
            ValidateOpenProbability(p);
            z = _inverse.StandardNormalQuantile(p);
            outcome.Steps.Add($"Z = Φ⁻¹(P) = Φ⁻¹({P(p)}) = {F(z.Value)}");
        }

        if (!mu.HasValue)
        {
            Require(x.HasValue && sigma.HasValue && z.HasValue, "μ", "x, σ y Z (o P)");
            mu = x!.Value - z!.Value * sigma!.Value;
            outcome.Steps.Add($"μ = x − Z·σ = {F(x.Value)} − ({F(z.Value)})·{F(sigma.Value)} = {F(mu.Value)}");
        }

        if (!sigma.HasValue)
        {
            Require(x.HasValue && mu.HasValue && z.HasValue, "σ", "x, μ y Z (o P)");
            if (Math.Abs(z!.Value) < 1e-12)
            {
                throw new ArgumentException("Con Z = 0 no es posible despejar σ; revise los datos.");
            }

            sigma = (x!.Value - mu!.Value) / z.Value;
            if (sigma.Value <= 0)
            {
                throw new ArgumentException("El valor de σ despejado no es positivo; revise los datos.");
            }

            outcome.Steps.Add($"σ = (x − μ) / Z = ({F(x.Value)} − {F(mu.Value)}) / {F(z.Value)} = {F(sigma.Value)}");
        }

        if (!x.HasValue)
        {
            Require(z.HasValue, "x", "Z o P(X ≤ x)");
            x = mu!.Value + z!.Value * sigma!.Value;
            outcome.Steps.Add($"x = μ + Z·σ = {F(mu.Value)} + ({F(z.Value)})·{F(sigma.Value)} = {F(x.Value)}");
        }

        if (!z.HasValue)
        {
            z = (x!.Value - mu!.Value) / sigma!.Value;
            outcome.Steps.Add($"Z = (x − μ) / σ = ({F(x.Value)} − {F(mu.Value)}) / {F(sigma.Value)} = {F(z.Value)}");
        }
        else if (input.X.HasValue && input.Mu.HasValue && input.Sigma.HasValue)
        {
            double zCalculated = (x!.Value - mu!.Value) / sigma!.Value;
            if (Math.Abs(zCalculated - z.Value) > 1e-6)
            {
                throw new ArgumentException(
                    $"Los datos son inconsistentes: (x − μ) / σ = {F(zCalculated)} no coincide con Z = {F(z.Value)}.");
            }
        }

        double probability = MathHelperService.StandardNormalCdf(z.Value);
        outcome.Steps.Add($"P(X ≤ x) = Φ(Z) = Φ({F(z.Value)}) = {P(probability)}");

        outcome.Values["mu"] = mu!.Value;
        outcome.Values["sigma"] = sigma!.Value;
        outcome.Values["x"] = x!.Value;
        outcome.Values["z"] = z.Value;
        outcome.Values["p"] = probability;
        return outcome;
    }

    /// <summary>
    /// Calcula ν y el estadístico χ² si hay datos muestrales, y despeja x si falta
    /// a partir de la probabilidad P(χ² ≤ x).
    /// </summary>
    public SolveOutcome SolveChiSquare(CalculationInput input)
    {
        var outcome = new SolveOutcome();
        int? degrees = input.Degrees;
        double? x = input.X;

        if (input.SampleSize.HasValue && input.SampleVariance.HasValue && input.ReferenceVariance.HasValue)
        {
            int n = input.SampleSize.Value;
            double s2 = input.SampleVariance.Value;
            double sigma0Sq = input.ReferenceVariance.Value;
            double statistic = _chiSquare.ComputeStatistic(n, s2, sigma0Sq);

            if (!degrees.HasValue)
            {
                degrees = n - 1;
                outcome.Steps.Add($"ν = n − 1 = {n} − 1 = {degrees.Value}");
            }

            outcome.Steps.Add(
                $"χ² = (n − 1)·S² / σ₀² = ({n} − 1)·{F(s2)} / {F(sigma0Sq)} = {F(statistic)}");

            x ??= statistic;
        }

        Require(degrees.HasValue, "ν", "los grados de libertad o los datos muestrales n, S² y σ₀²");
        int nu = degrees!.Value;
        if (nu < 1)
        {
            throw new ArgumentException("Los grados de libertad ν deben ser mayores o iguales que 1.");
        }

        if (!x.HasValue && input.Probability.HasValue)
        {
            double p = input.Probability.Value;
            ValidateOpenProbability(p);
            x = _inverse.ChiSquareQuantile(p, nu, v => _chiSquare.CumulativeLeft(v, nu));
            outcome.Steps.Add($"x tal que P(χ² ≤ x) = {P(p)}  →  x = {F(x.Value)} (bisección sobre la CDF)");
        }

        Require(x.HasValue, "x", "x o la probabilidad P(χ² ≤ x)");
        outcome.Values["nu"] = nu;
        outcome.Values["x"] = x!.Value;
        outcome.Values["p"] = _chiSquare.CumulativeLeft(x.Value, nu);
        return outcome;
    }

    /// <summary>
    /// Calcula F = S₁² / S₂² si hay varianzas, y despeja x si falta a partir de P(F ≤ x).
    /// </summary>
    public SolveOutcome SolveFisher(CalculationInput input)
    {
        var outcome = new SolveOutcome();
        double? x = input.X;

        if (input.VarianceOne.HasValue && input.VarianceTwo.HasValue)
        {
            double s1 = input.VarianceOne.Value;
            double s2 = input.VarianceTwo.Value;
            double statistic = _fisher.ComputeStatistic(s1, s2);
            outcome.Steps.Add($"F = S₁² / S₂² = {F(s1)} / {F(s2)} = {F(statistic)}");
            x ??= statistic;
        }

        Require(input.DegreesOne.HasValue && input.DegreesTwo.HasValue, "x", "ν₁ y ν₂");
        int d1 = input.DegreesOne!.Value;
        int d2 = input.DegreesTwo!.Value;
        if (d1 < 1 || d2 < 1)
        {
            throw new ArgumentException("Los grados de libertad ν₁ y ν₂ deben ser enteros mayores o iguales que 1.");
        }

        if (!x.HasValue && input.Probability.HasValue)
        {
            double p = input.Probability.Value;
            ValidateOpenProbability(p);
            x = _inverse.FisherQuantile(p, v => _fisher.CumulativeLeft(v, d1, d2));
            outcome.Steps.Add($"x tal que P(F ≤ x) = {P(p)}  →  x = {F(x.Value)} (bisección sobre la CDF)");
        }

        Require(x.HasValue, "x", "x o la probabilidad P(F ≤ x)");
        outcome.Values["d1"] = d1;
        outcome.Values["d2"] = d2;
        outcome.Values["x"] = x!.Value;
        outcome.Values["p"] = _fisher.CumulativeLeft(x.Value, d1, d2);
        return outcome;
    }

    private static void Require(bool condition, string target, string needed)
    {
        if (!condition)
        {
            throw new ArgumentException($"Para despejar {target} se necesitan {needed}.");
        }
    }

    private static void ValidateOpenProbability(double p)
    {
        if (p <= 0 || p >= 1)
        {
            throw new ArgumentException("La probabilidad debe cumplir 0 < P < 1.");
        }
    }

    private static string F(double value) => ReportFormatService.Number(value);

    private static string P(double value) => ReportFormatService.Probability(value);
}
