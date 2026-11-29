namespace BenchProbability.Services;

/// <summary>
/// Funciones matemáticas implementadas desde cero (sin dependencias externas).
/// Incluye log-factoriales, función Gamma (aproximación de Lanczos),
/// integración numérica (Simpson adaptativo) y funciones especiales
/// para las funciones de distribución acumulada.
/// </summary>
public static class MathHelperService
{
    // Coeficientes de Lanczos (g = 7, n = 9)
    private static readonly double[] LanczosCoefficients =
    {
        0.99999999999980993,
        676.5203681218851,
        -1259.1392167224028,
        771.32342877765313,
        -176.61503916999385,
        12.507343278686905,
        -0.13857109526572012,
        9.9843695780195716e-6,
        1.5056327351493116e-7
    };

    private const double LanczosG = 7.0;
    private const double Epsilon = 1e-14;
    private const int MaxIterations = 500;

    /// <summary>
    /// Logaritmo natural de la función Gamma, Γ(x), para x > 0.
    /// </summary>
    public static double LogGamma(double x)
    {
        if (x <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(x), "El argumento de LogGamma debe ser mayor que cero.");
        }

        if (x < 0.5)
        {
            // Reflexión: ln Γ(x) = ln(π / sen(πx)) − ln Γ(1 − x)
            return Math.Log(Math.PI / Math.Abs(Math.Sin(Math.PI * x))) - LogGamma(1.0 - x);
        }

        x -= 1.0;
        double a = LanczosCoefficients[0];
        double t = x + LanczosG + 0.5;
        for (int i = 1; i < LanczosCoefficients.Length; i++)
        {
            a += LanczosCoefficients[i] / (x + i);
        }

        return 0.5 * Math.Log(2 * Math.PI) + (x + 0.5) * Math.Log(t) - t + Math.Log(a);
    }

    /// <summary>
    /// Función Gamma, Γ(x), calculada a partir de su logaritmo.
    /// </summary>
    public static double Gamma(double x)
    {
        return Math.Exp(LogGamma(x));
    }

    /// <summary>
    /// Logaritmo natural del factorial, ln(n!), usando ln Γ(n + 1).
    /// Evita desbordamiento en combinatorias grandes.
    /// </summary>
    public static double LogFactorial(int n)
    {
        if (n < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(n), "El factorial no está definido para números negativos.");
        }

        if (n <= 1)
        {
            return 0.0;
        }

        return LogGamma(n + 1.0);
    }

    /// <summary>
    /// Logaritmo natural del coeficiente binomial, ln C(n, k).
    /// </summary>
    public static double LogBinomialCoefficient(int n, int k)
    {
        return LogFactorial(n) - LogFactorial(k) - LogFactorial(n - k);
    }

    /// <summary>
    /// Integra una función entre a y b con Simpson adaptativo de alta precisión.
    /// </summary>
    public static double IntegrateAdaptiveSimpson(Func<double, double> function, double a, double b, double tolerance = 1e-10)
    {
        double fa = function(a);
        double fb = function(b);
        double m = (a + b) / 2.0;
        double fm = function(m);
        double whole = SimpsonRule(a, b, fa, fm, fb);
        return AdaptiveSimpsonRecursive(function, a, b, fa, fm, fb, whole, tolerance, 50);
    }

    private static double SimpsonRule(double a, double b, double fa, double fm, double fb)
    {
        return (b - a) / 6.0 * (fa + 4 * fm + fb);
    }

    private static double AdaptiveSimpsonRecursive(
        Func<double, double> function,
        double a, double b,
        double fa, double fm, double fb,
        double whole, double tolerance, int depth)
    {
        double m = (a + b) / 2.0;
        double lm = (a + m) / 2.0;
        double rm = (m + b) / 2.0;
        double flm = function(lm);
        double frm = function(rm);
        double left = SimpsonRule(a, m, fa, flm, fm);
        double right = SimpsonRule(m, b, fm, frm, fb);
        double delta = left + right - whole;

        if (depth <= 0 || Math.Abs(delta) <= 15 * tolerance)
        {
            return left + right + delta / 15.0;
        }

        return AdaptiveSimpsonRecursive(function, a, m, fa, flm, fm, left, tolerance / 2, depth - 1)
             + AdaptiveSimpsonRecursive(function, m, b, fm, frm, fb, right, tolerance / 2, depth - 1);
    }

    /// <summary>
    /// Función de error erf(x), obtenida mediante integración numérica de la gaussiana.
    /// </summary>
    public static double Erf(double x)
    {
        double sign = x < 0 ? -1.0 : 1.0;
        double ax = Math.Abs(x);
        double value = 2.0 / Math.Sqrt(Math.PI) * IntegrateAdaptiveSimpson(t => Math.Exp(-t * t), 0, ax, 1e-13);
        return sign * value;
    }

    /// <summary>
    /// Función de distribución acumulada de la normal estándar Φ(z),
    /// integrando la densidad desde −∞ con regla de Simpson adaptativa.
    /// </summary>
    public static double StandardNormalCdf(double z)
    {
        if (z < -40) return 0.0;
        if (z > 40) return 1.0;

        // Para |z| grande se integra desde 0 y se usa simetría para mayor precisión.
        if (z >= 0)
        {
            double halfArea = IntegrateAdaptiveSimpson(StandardNormalPdf, 0.0, z, 1e-13);
            return 0.5 + halfArea;
        }

        double tail = IntegrateAdaptiveSimpson(StandardNormalPdf, 0.0, -z, 1e-13);
        return 0.5 - tail;
    }

    /// <summary>
    /// Densidad de la normal estándar, φ(z).
    /// </summary>
    public static double StandardNormalPdf(double z)
    {
        return Math.Exp(-0.5 * z * z) / Math.Sqrt(2 * Math.PI);
    }

    /// <summary>
    /// Función Gamma incompleta regularizada inferior P(a, x), mediante serie
    /// (x &lt; a + 1) o fracción continua (en caso contrario).
    /// Se usa para la función de distribución de la Chi-Cuadrada.
    /// </summary>
    public static double RegularizedLowerGamma(double a, double x)
    {
        if (x <= 0) return 0.0;

        if (x < a + 1.0)
        {
            return GammaSeries(a, x);
        }

        return 1.0 - GammaContinuedFraction(a, x);
    }

    private static double GammaSeries(double a, double x)
    {
        double sum = 1.0 / a;
        double term = sum;
        double ap = a;
        for (int n = 1; n <= MaxIterations; n++)
        {
            ap += 1.0;
            term *= x / ap;
            sum += term;
            if (Math.Abs(term) < Math.Abs(sum) * Epsilon) break;
        }

        return sum * Math.Exp(-x + a * Math.Log(x) - LogGamma(a));
    }

    private static double GammaContinuedFraction(double a, double x)
    {
        const double tiny = 1e-300;
        double b = x + 1.0 - a;
        double c = 1.0 / tiny;
        double d = 1.0 / b;
        double h = d;
        for (int i = 1; i <= MaxIterations; i++)
        {
            double an = -i * (i - a);
            b += 2.0;
            d = an * d + b;
            if (Math.Abs(d) < tiny) d = tiny;
            c = b + an / c;
            if (Math.Abs(c) < tiny) c = tiny;
            d = 1.0 / d;
            double del = d * c;
            h *= del;
            if (Math.Abs(del - 1.0) < Epsilon) break;
        }

        return Math.Exp(-x + a * Math.Log(x) - LogGamma(a)) * h;
    }

    /// <summary>
    /// Función Beta incompleta regularizada I_x(a, b), mediante fracción continua
    /// (algoritmo de Lentz). Se usa para la función de distribución de la F de Fisher-Snedecor.
    /// </summary>
    public static double RegularizedIncompleteBeta(double x, double a, double b)
    {
        if (x <= 0) return 0.0;
        if (x >= 1) return 1.0;

        double logFront = LogGamma(a + b) - LogGamma(a) - LogGamma(b)
                          + a * Math.Log(x) + b * Math.Log(1.0 - x);
        double front = Math.Exp(logFront);

        if (x < (a + 1.0) / (a + b + 2.0))
        {
            return front * BetaContinuedFraction(x, a, b) / a;
        }

        return 1.0 - front * BetaContinuedFraction(1.0 - x, b, a) / b;
    }

    private static double BetaContinuedFraction(double x, double a, double b)
    {
        const double tiny = 1e-300;
        double qab = a + b;
        double qap = a + 1.0;
        double qam = a - 1.0;
        double c = 1.0;
        double d = 1.0 - qab * x / qap;
        if (Math.Abs(d) < tiny) d = tiny;
        d = 1.0 / d;
        double h = d;

        for (int m = 1; m <= MaxIterations; m++)
        {
            int m2 = 2 * m;
            double aa = m * (b - m) * x / ((qam + m2) * (a + m2));
            d = 1.0 + aa * d;
            if (Math.Abs(d) < tiny) d = tiny;
            c = 1.0 + aa / c;
            if (Math.Abs(c) < tiny) c = tiny;
            d = 1.0 / d;
            h *= d * c;

            aa = -(a + m) * (qab + m) * x / ((a + m2) * (qap + m2));
            d = 1.0 + aa * d;
            if (Math.Abs(d) < tiny) d = tiny;
            c = 1.0 + aa / c;
            if (Math.Abs(c) < tiny) c = tiny;
            d = 1.0 / d;
            double del = d * c;
            h *= del;
            if (Math.Abs(del - 1.0) < Epsilon) break;
        }

        return h;
    }
}
