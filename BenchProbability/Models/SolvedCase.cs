namespace BenchProbability.Models;

/// <summary>
/// Resultado completo de un cálculo: reporte textual, valores despejados y
/// datos necesarios para dibujar la gráfica (densidad o masas discretas).
/// </summary>
public sealed class SolvedCase
{
    /// <summary>Reporte paso a paso.</summary>
    public DistributionReport Report { get; init; } = new();

    /// <summary>Clave de distribución (normal, chiSquare, fisher, binomial, hypergeometric, poisson).</summary>
    public string Distribution { get; init; } = string.Empty;

    /// <summary>Valores numéricos finales, incluidos los despejados (por ejemplo "mu", "x", "p").</summary>
    public Dictionary<string, double> Resolved { get; } = new();

    /// <summary>Verdadero para distribuciones continuas (se dibuja una curva).</summary>
    public bool IsContinuous { get; init; }

    /// <summary>Densidad f(x) para distribuciones continuas.</summary>
    public Func<double, double>? Density { get; init; }

    /// <summary>Límite inferior del dominio graficado.</summary>
    public double XMin { get; init; }

    /// <summary>Límite superior del dominio graficado.</summary>
    public double XMax { get; init; }

    /// <summary>Media para dibujar la línea punteada; nula si no aplica.</summary>
    public double? Mean { get; init; }

    /// <summary>Valor de referencia del evento continuo (x para colas, nulo si no aplica).</summary>
    public double? EventX { get; init; }

    /// <summary>Primer valor k de la masa discreta.</summary>
    public int DiscreteFirst { get; init; }

    /// <summary>Masas P(X = i) desde <see cref="DiscreteFirst"/>.</summary>
    public double[] Masses { get; init; } = Array.Empty<double>();

    /// <summary>Valor k del evento discreto (nulo si la gráfica muestra toda la distribución).</summary>
    public int? EventK { get; init; }

    /// <summary>Título de la gráfica.</summary>
    public string ChartTitle { get; init; } = string.Empty;

    /// <summary>Subtítulo de la gráfica, por ejemplo los parámetros.</summary>
    public string ChartCaption { get; init; } = string.Empty;
}
