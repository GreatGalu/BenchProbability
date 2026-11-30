namespace BenchProbability.Services;

/// <summary>
/// Resolución inversa: calcula cuantiles y despeja parámetros a partir de probabilidades.
/// Usa bisección sobre las funciones de distribución acumulada, que son monótonas,
/// por lo que el método es robusto y no requiere derivadas.
/// </summary>
public sealed class InverseSolverService
{
    private const int MaxBisectionIterations = 200;
    private const double Tolerance = 1e-10;

    /// <summary>
    /// Cuantil normal estándar Φ⁻¹(p): devuelve z tal que Φ(z) = p, con 0 &lt; p &lt; 1.
    /// </summary>
    public double StandardNormalQuantile(double p)
    {
        ValidateOpenProbability(p);
        return Bisect(z => MathHelperService.StandardNormalCdf(z), p, -40.0, 40.0);
    }

    /// <summary>
    /// Valor x de la normal N(μ, σ) tal que P(X ≤ x) = p, es decir x = μ + Φ⁻¹(p)·σ.
    /// </summary>
    public double NormalQuantile(double p, double mu, double sigma)
    {
        ValidateSigma(sigma);
        return mu + StandardNormalQuantile(p) * sigma;
    }

    /// <summary>
    /// Valor crítico χ² tal que P(χ² ≤ x) = p, para ν grados de libertad.
    /// </summary>
    public double ChiSquareQuantile(double p, int degrees, Func<double, double> cdf)
    {
        ValidateOpenProbability(p);
        double upper = Math.Max(10.0, degrees * 4.0);
        while (cdf(upper) < p && upper < 1e7)
        {
            upper *= 2.0;
        }
        return Bisect(cdf, p, 0.0, upper);
    }

    /// <summary>
    /// Valor crítico F tal que P(F ≤ x) = p, mediante inversión numérica de la CDF.
    /// </summary>
    public double FisherQuantile(double p, Func<double, double> cdf)
    {
        ValidateOpenProbability(p);
        double upper = 10.0;
        while (cdf(upper) < p && upper < 1e7)
        {
            upper *= 2.0;
        }
        return Bisect(cdf, p, 0.0, upper);
    }

    /// <summary>
    /// Despeja λ de Poisson tal que P(X ≤ k) = p. La CDF es decreciente en λ.
    /// </summary>
    public double PoissonLambdaFromCumulative(double p, int k, Func<double, double> cdfLeftGivenLambda)
    {
        ValidateOpenProbability(p);
        if (k < 0)
        {
            throw new ArgumentException("El valor de k debe ser mayor o igual que 0.");
        }

        double low = 0.0;
        double high = Math.Max(10.0, k * 3.0 + 10.0);
        while (cdfLeftGivenLambda(high) > p && high < 1e6)
        {
            high *= 2.0;
        }

        for (int i = 0; i < MaxBisectionIterations; i++)
        {
            double mid = (low + high) / 2.0;
            double value = cdfLeftGivenLambda(mid);
            if (Math.Abs(value - p) < Tolerance || high - low < Tolerance)
            {
                return mid;
            }

            // Como la CDF decrece con λ: si F(mid) > p, la solución está a la derecha.
            if (value > p)
            {
                low = mid;
            }
            else
            {
                high = mid;
            }
        }

        return (low + high) / 2.0;
    }

    /// <summary>
    /// Bisección genérica para una función creciente f en [low, high] con f(x) = target.
    /// </summary>
    private static double Bisect(Func<double, double> f, double target, double low, double high)
    {
        for (int i = 0; i < MaxBisectionIterations; i++)
        {
            double mid = (low + high) / 2.0;
            double value = f(mid);

            if (Math.Abs(value - target) < Tolerance || high - low < Tolerance)
            {
                return mid;
            }

            if (value < target)
            {
                low = mid;
            }
            else
            {
                high = mid;
            }
        }

        return (low + high) / 2.0;
    }

    private static void ValidateOpenProbability(double p)
    {
        if (p <= 0 || p >= 1)
        {
            throw new ArgumentException("La probabilidad debe cumplir 0 < p < 1.");
        }
    }

    private static void ValidateSigma(double sigma)
    {
        if (sigma <= 0)
        {
            throw new ArgumentException("La desviación estándar σ debe ser mayor que cero.");
        }
    }
}
