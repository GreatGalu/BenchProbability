using BenchProbability.Models;

namespace BenchProbability.Services;

/// <summary>
/// Despeja datos faltantes de las distribuciones discretas (Binomial, Hipergeométrica y Poisson).
/// Si falta k, el resultado indica que debe graficarse toda la distribución.
/// </summary>
public sealed class DiscreteSolverService
{
    private readonly InverseSolverService _inverse = new();
    private readonly DiscreteDistributionService _discrete = new();

    /// <summary>Poisson: tope de cola para la gráfica completa (99.99 %).</summary>
    public const double PoissonCoverage = 0.9999;

    /// <summary>
    /// Binomial: si falta p usa p = μ / n; si falta n usa n = round(μ / p).
    /// </summary>
    public SolveOutcome SolveBinomial(CalculationInput input)
    {
        var outcome = new SolveOutcome();
        int? trials = input.Trials;
        double? p = input.P;

        if (!p.HasValue && input.Mu.HasValue && trials.HasValue)
        {
            if (trials.Value < 1)
            {
                throw new ArgumentException("El número de ensayos n debe ser al menos 1.");
            }

            p = input.Mu.Value / trials.Value;
            outcome.Steps.Add($"p = μ / n = {Num(input.Mu.Value)} / {trials.Value} = {Num(p.Value)}");
        }

        if (!trials.HasValue && input.Mu.HasValue && p.HasValue)
        {
            if (p.Value <= 0)
            {
                throw new ArgumentException("p debe ser mayor que 0 para despejar n.");
            }

            double raw = input.Mu.Value / p.Value;
            long rounded = (long)Math.Round(raw, MidpointRounding.AwayFromZero);
            trials = (int)Math.Clamp(rounded, 1L, int.MaxValue);
            outcome.Steps.Add($"n = μ / p = {Num(input.Mu.Value)} / {Num(p.Value)} = {Num(input.Mu.Value / p.Value)}  →  n = round(...) = {trials.Value}");
        }

        if (!trials.HasValue || !p.HasValue)
        {
            throw new ArgumentException("Para la Binomial se necesitan n y p, o μ junto con uno de ellos.");
        }

        if (trials.Value < 0)
        {
            throw new ArgumentException("El número de ensayos n debe ser mayor o igual que 0.");
        }

        if (p.Value < 0 || p.Value > 1)
        {
            throw new ArgumentException("La probabilidad p debe cumplir 0 ≤ p ≤ 1.");
        }

        outcome.Values["n"] = trials.Value;
        outcome.Values["p"] = p.Value;
        if (input.K.HasValue)
        {
            outcome.Values["k"] = input.K.Value;
        }
        return outcome;
    }

    /// <summary>
    /// Hipergeométrica: valida N, K, n y, si se da, k dentro del rango válido.
    /// </summary>
    public SolveOutcome SolveHypergeometric(CalculationInput input)
    {
        var outcome = new SolveOutcome();
        if (!input.Population.HasValue || !input.Successes.HasValue || !input.Sample.HasValue)
        {
            throw new ArgumentException("Para la Hipergeométrica se necesitan N, K y n.");
        }

        int bigN = input.Population.Value;
        int bigK = input.Successes.Value;
        int n = input.Sample.Value;

        if (input.K.HasValue)
        {
            _discrete.ValidateHypergeometric(bigN, bigK, n, input.K.Value);
            outcome.Values["k"] = input.K.Value;
        }
        else
        {
            var (min, max) = _discrete.HypergeometricRange(bigN, bigK, n);
            outcome.Steps.Add($"k no ingresado: se grafica todo el rango válido {min} ≤ k ≤ {max}");
        }

        outcome.Values["N"] = bigN;
        outcome.Values["K"] = bigK;
        outcome.Values["n"] = n;
        return outcome;
    }

    /// <summary>
    /// Poisson: si falta λ y se da P(X ≤ k) (o P(X = 0) con k = 0), despeja λ numéricamente.
    /// </summary>
    public SolveOutcome SolvePoisson(CalculationInput input)
    {
        var outcome = new SolveOutcome();
        double? lambda = input.Lambda;

        if (!lambda.HasValue && input.Probability.HasValue)
        {
            double p = input.Probability.Value;
            if (p <= 0 || p >= 1)
            {
                throw new ArgumentException("La probabilidad debe cumplir 0 < P < 1.");
            }

            int k = input.K ?? 0;
            if (!input.K.HasValue)
            {
                outcome.Steps.Add("k no ingresado: se asume k = 0 para P(X = 0).");
            }

            lambda = _inverse.PoissonLambdaFromCumulative(p, k, l => _discrete.PoissonCumulativeLeft(k, l));
            outcome.Steps.Add($"λ tal que P(X ≤ {k}) = {P(p)}  →  λ = {Num(lambda.Value)} (bisección sobre la CDF)");
        }

        if (!lambda.HasValue)
        {
            throw new ArgumentException("Para Poisson ingrese λ, o bien P(X ≤ k) para despejarlo.");
        }

        if (lambda.Value < 0)
        {
            throw new ArgumentException("El parámetro λ debe ser mayor o igual que 0.");
        }

        outcome.Values["lambda"] = lambda.Value;
        if (input.K.HasValue)
        {
            outcome.Values["k"] = input.K.Value;
        }
        return outcome;
    }

    /// <summary>
    /// Último k con masa relevante para la gráfica completa de Poisson (cobertura 99.99 %).
    /// </summary>
    public int PoissonCoverageLimit(double lambda)
    {
        double cumulative = 0.0;
        int k = 0;
        while (k < 100000)
        {
            cumulative += _discrete.PoissonPmf(k, lambda);
            if (cumulative >= PoissonCoverage)
            {
                return k;
            }
            k++;
        }
        return k;
    }

    private static string Num(double value) => ReportFormatService.Number(value);

    private static string P(double value) => ReportFormatService.Probability(value);
}
