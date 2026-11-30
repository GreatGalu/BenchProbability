namespace BenchProbability.Models;

/// <summary>
/// Evento que la gráfica debe resaltar.
/// </summary>
public enum ChartEvent
{
    /// <summary>Un solo valor: X = k (discreta) o intervalo seleccionado.</summary>
    Exact,

    /// <summary>Cola izquierda: X ≤ k o X ≤ x.</summary>
    LeftTail,

    /// <summary>Cola derecha: X ≥ k o X ≥ x.</summary>
    RightTail
}
