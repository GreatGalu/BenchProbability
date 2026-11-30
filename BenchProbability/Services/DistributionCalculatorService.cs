using BenchProbability.Models;

namespace BenchProbability.Services;

/// <summary>
/// Orquesta los cálculos de las seis distribuciones: despeja datos faltantes,
/// arma el reporte paso a paso y prepara los datos de la gráfica.
/// No contiene interfaz gráfica.
/// </summary>
public sealed class DistributionCalculatorService
{
    private readonly MissingValueSolverService _continuousSolver = new();
    private readonly DiscreteSolverService _discreteSolver = new();
    private readonly NormalDistributionService _normal = new();
    private readonly ChiSquareDistributionService _chiSquare = new();
    private readonly FisherDistributionService _fisher = new();
    private readonly DiscreteDistributionService _discrete = new();

    /// <summary>Calcula el caso completo según la clave de distribución de la entrada.</summary>
    public SolvedCase Calculate(CalculationInput input)
    {
        return input.Distribution switch
        {
            "normal" => CalculateNormal(input),
            "chiSquare" => CalculateChiSquare(input),
            "fisher" => CalculateFisher(input),
            "binomial" => CalculateBinomial(input),
            "hypergeometric" => CalculateHypergeometric(input),
            "poisson" => CalculatePoisson(input),
            _ => throw new ArgumentException("Distribución desconocida.")
        };
    }

    /// <summary>
    /// Calcula la probabilidad y la etiqueta de un evento para mostrarla junto a la gráfica.
    /// </summary>
    public (string Label, double Probability) GetEventSummary(SolvedCase solved, ChartEvent ev, double? intervalA, double? intervalB)
    {
        if (solved.IsContinuous)
        {
            return ContinuousEvent(solved, ev, intervalA, intervalB);
        }

        return DiscreteEvent(solved, ev);
    }

    // ───────────────────────────── NORMAL ─────────────────────────────

    private SolvedCase CalculateNormal(CalculationInput input)
    {
        var outcome = _continuousSolver.SolveNormal(input);
        double mu = outcome.Values["mu"];
        double sigma = outcome.Values["sigma"];

        double xMin = input.RefMin ?? mu - 4 * sigma;
        double xMax = input.RefMax ?? mu + 4 * sigma;
        if (xMax <= xMin)
        {
            throw new ArgumentException("El rango de referencia debe cumplir x mín < x máx.");
        }

        DistributionReport report;
        if (input.Intervals.Count > 0)
        {
            report = _normal.BuildIntervalReport(input.Intervals, mu, sigma);
        }
        else if (outcome.Values.ContainsKey("x"))
        {
            report = _normal.BuildPointReport(outcome.Values["x"], mu, sigma);
        }
        else
        {
            report = BuildEmpiricalRuleReport(mu, sigma);
        }
        report.Derivation.AddRange(outcome.Steps);

        var solved = new SolvedCase
        {
            Report = report,
            Distribution = "normal",
            IsContinuous = true,
            Density = v => _normal.Density(v, mu, sigma),
            XMin = xMin,
            XMax = xMax,
            Mean = mu,
            EventX = outcome.Values.TryGetValue("x", out double xValue) ? xValue : (double?)null,
            ChartTitle = "Distribución Normal N(μ, σ²)",
            ChartCaption = $"μ = {F(mu)}   σ = {F(sigma)}"
        };
        CopyResolved(solved, outcome);
        return solved;
    }

    private DistributionReport BuildEmpiricalRuleReport(double mu, double sigma)
    {
        var report = new DistributionReport
        {
            DistributionName = "Distribución Normal — regla empírica",
            TheoreticalFormula = "P(μ − kσ ≤ X ≤ μ + kσ) para k = 1, 2, 3",
            Substitution = $"μ = {F(mu)},  σ = {F(sigma)},  σ² = {F(sigma * sigma)}"
        };

        for (int k = 1; k <= 3; k++)
        {
            double a = mu - k * sigma;
            double b = mu + k * sigma;
            var result = _normal.CalculateInterval(a, b, mu, sigma);
            report.Probabilities.Add(new ProbabilityResult
            {
                Label = $"P(μ − {k}σ ≤ X ≤ μ + {k}σ)",
                Value = result.Probability
            });
            report.Notes.Add($"k = {k}: [{F(a)}, {F(b)}]  →  Z₁ = −{k},  Z₂ = {k}");
        }

        report.Parameters.Add(new ParameterResult { Name = "Media (μ)", Value = mu });
        report.Parameters.Add(new ParameterResult { Name = "Varianza (σ²)", Value = sigma * sigma });
        report.Parameters.Add(new ParameterResult { Name = "Desviación estándar (σ)", Value = sigma });
        return report;
    }

    // ───────────────────────────── CHI-CUADRADA ─────────────────────────────

    private SolvedCase CalculateChiSquare(CalculationInput input)
    {
        var outcome = _continuousSolver.SolveChiSquare(input);
        int nu = (int)outcome.Values["nu"];
        double x = outcome.Values["x"];

        var report = _chiSquare.BuildReport(x, nu);
        report.Derivation.AddRange(outcome.Steps);

        var solved = new SolvedCase
        {
            Report = report,
            Distribution = "chiSquare",
            IsContinuous = true,
            Density = v => _chiSquare.Density(v, nu),
            XMin = 0,
            XMax = Math.Max(x * 1.8, nu + 4 * Math.Sqrt(2.0 * nu)),
            Mean = nu,
            EventX = x,
            ChartTitle = "Distribución Chi-Cuadrada χ²(ν)",
            ChartCaption = $"ν = {nu}   x = {F(x)}"
        };
        CopyResolved(solved, outcome);
        return solved;
    }

    // ───────────────────────────── F DE FISHER ─────────────────────────────

    private SolvedCase CalculateFisher(CalculationInput input)
    {
        var outcome = _continuousSolver.SolveFisher(input);
        int d1 = (int)outcome.Values["d1"];
        int d2 = (int)outcome.Values["d2"];
        double x = outcome.Values["x"];

        var report = _fisher.BuildReport(x, d1, d2);
        report.Derivation.AddRange(outcome.Steps);

        var solved = new SolvedCase
        {
            Report = report,
            Distribution = "fisher",
            IsContinuous = true,
            Density = v => _fisher.Density(v, d1, d2),
            XMin = 0,
            XMax = Math.Max(x * 2.5, 5.0),
            Mean = null,
            EventX = x,
            ChartTitle = "Distribución F de Fisher-Snedecor F(ν₁, ν₂)",
            ChartCaption = $"ν₁ = {d1}   ν₂ = {d2}   x = {F(x)}"
        };
        CopyResolved(solved, outcome);
        return solved;
    }

    // ───────────────────────────── BINOMIAL ─────────────────────────────

    private SolvedCase CalculateBinomial(CalculationInput input)
    {
        var outcome = _discreteSolver.SolveBinomial(input);
        int n = (int)outcome.Values["n"];
        double p = outcome.Values["p"];
        double[] masses = Enumerable.Range(0, n + 1).Select(i => _discrete.BinomialPmf(i, n, p)).ToArray();
        double mean = n * p;
        double variance = n * p * (1 - p);

        string formula = "P(X = k) = C(n, k) · p^k · (1 − p)^(n − k)";
        string substitution = $"n = {n},  p = {F(p)}";

        if (outcome.Values.ContainsKey("k"))
        {
            int k = (int)outcome.Values["k"];
            if (k < 0 || k > n)
            {
                throw new ArgumentException("El número de éxitos k debe cumplir 0 ≤ k ≤ n.");
            }

            var report = _discrete.BuildBinomialReport(k, n, p);
            report.Derivation.AddRange(outcome.Steps);
            return DiscreteCase(report, "binomial", 0, masses, k, "Distribución Binomial Bin(n, p)", $"n = {n}   p = {F(p)}", outcome);
        }

        var full = BuildFullReport("Distribución Binomial Bin(n, p) — distribución completa", formula, substitution, 0, masses, mean, variance, outcome.Steps);
        return DiscreteCase(full, "binomial", 0, masses, null, "Distribución Binomial Bin(n, p)", $"n = {n}   p = {F(p)}", outcome);
    }

    // ───────────────────────────── HIPERGEOMÉTRICA ─────────────────────────────

    private SolvedCase CalculateHypergeometric(CalculationInput input)
    {
        var outcome = _discreteSolver.SolveHypergeometric(input);
        int bigN = (int)outcome.Values["N"];
        int bigK = (int)outcome.Values["K"];
        int n = (int)outcome.Values["n"];
        var (min, max) = _discrete.HypergeometricRange(bigN, bigK, n);

        double[] masses = Enumerable.Range(min, max - min + 1)
                                    .Select(i => _discrete.HypergeometricPmf(i, bigN, bigK, n))
                                    .ToArray();
        double p = (double)bigK / bigN;
        double mean = n * p;
        double variance = bigN > 1 ? n * p * (1 - p) * (bigN - n) / (bigN - 1.0) : 0.0;

        string title = "Distribución Hipergeométrica H(N, K, n)";
        string caption = $"N = {bigN}   K = {bigK}   n = {n}";

        if (outcome.Values.ContainsKey("k"))
        {
            int k = (int)outcome.Values["k"];
            var report = _discrete.BuildHypergeometricReport(k, bigN, bigK, n);
            report.Derivation.AddRange(outcome.Steps);
            return DiscreteCase(report, "hypergeometric", min, masses, k, title, caption, outcome);
        }

        string formula = "P(X = k) = C(K, k) · C(N − K, n − k) / C(N, n)";
        string substitution = $"N = {bigN},  K = {bigK},  n = {n}\nRango válido: {min} ≤ k ≤ {max}";
        var full = BuildFullReport(title + " — distribución completa", formula, substitution, min, masses, mean, variance, outcome.Steps);
        return DiscreteCase(full, "hypergeometric", min, masses, null, title, caption, outcome);
    }

    // ───────────────────────────── POISSON ─────────────────────────────

    private SolvedCase CalculatePoisson(CalculationInput input)
    {
        var outcome = _discreteSolver.SolvePoisson(input);
        double lambda = outcome.Values["lambda"];
        string title = "Distribución de Poisson Pois(λ)";
        string caption = $"λ = {F(lambda)}";
        string formula = "P(X = k) = e^(−λ) · λ^k / k!,   k = 0, 1, 2, …";

        if (outcome.Values.ContainsKey("k"))
        {
            int k = (int)outcome.Values["k"];
            if (k < 0)
            {
                throw new ArgumentException("El número de eventos k debe ser mayor o igual que 0.");
            }

            int limit = Math.Max(k, _discreteSolver.PoissonCoverageLimit(lambda));
            double[] masses = Enumerable.Range(0, limit + 1).Select(i => _discrete.PoissonPmf(i, lambda)).ToArray();
            var report = _discrete.BuildPoissonReport(k, lambda);
            report.Derivation.AddRange(outcome.Steps);
            return DiscreteCase(report, "poisson", 0, masses, k, title, caption, outcome);
        }

        int kMax = _discreteSolver.PoissonCoverageLimit(lambda);
        double[] allMasses = Enumerable.Range(0, kMax + 1).Select(i => _discrete.PoissonPmf(i, lambda)).ToArray();
        string substitution = $"λ = {F(lambda)}\nSe grafica k = 0 … {kMax} (cobertura del 99.99 %)";
        var full = BuildFullReport("Distribución de Poisson Pois(λ) — distribución completa", formula, substitution, 0, allMasses, lambda, lambda, outcome.Steps);
        return DiscreteCase(full, "poisson", 0, allMasses, null, title, caption, outcome);
    }

    // ───────────────────────────── AYUDANTES ─────────────────────────────

    /// <summary>
    /// Reporte para la distribución discreta completa cuando no se ingresó k.
    /// </summary>
    private static DistributionReport BuildFullReport(
        string name,
        string formula,
        string substitution,
        int firstValue,
        double[] masses,
        double mean,
        double variance,
        List<string> steps)
    {
        var report = new DistributionReport
        {
            DistributionName = name,
            TheoreticalFormula = formula,
            Substitution = substitution
        };
        report.Derivation.AddRange(steps);

        double total = masses.Sum();
        int last = firstValue + masses.Length - 1;
        report.Probabilities.Add(new ProbabilityResult
        {
            Label = $"Σ P(X = k), k = {firstValue} … {last}",
            Value = total
        });

        int modeIndex = Array.IndexOf(masses, masses.Max());
        report.Notes.Add($"Moda: k = {firstValue + modeIndex}  →  P(X = {firstValue + modeIndex}) = {F(masses[modeIndex])}");
        report.Notes.Add("Gráfica: barras de P(X = k) para toda la distribución (sin evento resaltado).");

        report.Parameters.Add(new ParameterResult { Name = "Media (μ)", Value = mean });
        report.Parameters.Add(new ParameterResult { Name = "Varianza (σ²)", Value = variance });
        report.Parameters.Add(new ParameterResult { Name = "Desviación estándar (σ)", Value = Math.Sqrt(variance) });
        return report;
    }

    private static SolvedCase DiscreteCase(
        DistributionReport report,
        string distribution,
        int first,
        double[] masses,
        int? eventK,
        string title,
        string caption,
        SolveOutcome outcome)
    {
        var solved = new SolvedCase
        {
            Report = report,
            Distribution = distribution,
            IsContinuous = false,
            DiscreteFirst = first,
            Masses = masses,
            EventK = eventK,
            ChartTitle = title,
            ChartCaption = caption
        };
        CopyResolved(solved, outcome);
        return solved;
    }

    private static void CopyResolved(SolvedCase solved, SolveOutcome outcome)
    {
        foreach (var pair in outcome.Values)
        {
            solved.Resolved[pair.Key] = pair.Value;
        }
    }

    private (string Label, double Probability) ContinuousEvent(SolvedCase solved, ChartEvent ev, double? intervalA, double? intervalB)
    {
        if (intervalA.HasValue && intervalB.HasValue && solved.Distribution == "normal")
        {
            double mu = solved.Resolved["mu"];
            double sigma = solved.Resolved["sigma"];
            var result = _normal.CalculateInterval(intervalA.Value, intervalB.Value, mu, sigma);
            return ($"P({F(intervalA.Value)} ≤ X ≤ {F(intervalB.Value)})", result.Probability);
        }

        if (!solved.EventX.HasValue)
        {
            return ("Densidad", 0.0);
        }

        double x = solved.EventX.Value;
        double cdf = solved.Resolved.TryGetValue("p", out double p) ? p : 0.0;
        switch (ev)
        {
            case ChartEvent.LeftTail:
                return ($"P(X ≤ {F(x)})", cdf);
            case ChartEvent.RightTail:
                return ($"P(X ≥ {F(x)})", 1.0 - cdf);
            default:
                return ($"f({F(x)})", solved.Density?.Invoke(x) ?? 0.0);
        }
    }

    private static (string Label, double Probability) DiscreteEvent(SolvedCase solved, ChartEvent ev)
    {
        if (!solved.EventK.HasValue)
        {
            return ("Σ P(X = k)", solved.Masses.Sum());
        }

        int k = solved.EventK.Value;
        int first = solved.DiscreteFirst;
        int last = first + solved.Masses.Length - 1;

        switch (ev)
        {
            case ChartEvent.LeftTail:
            {
                double sum = 0;
                for (int i = first; i <= Math.Min(k, last); i++) sum += solved.Masses[i - first];
                return ($"P(X ≤ {k})", sum);
            }
            case ChartEvent.RightTail:
            {
                double sum = 0;
                for (int i = Math.Max(k, first); i <= last; i++) sum += solved.Masses[i - first];
                return ($"P(X ≥ {k})", sum);
            }
            default:
                double exact = (k >= first && k <= last) ? solved.Masses[k - first] : 0.0;
                return ($"P(X = {k})", exact);
        }
    }

    private static string F(double value) => ReportFormatService.Number(value);
}
