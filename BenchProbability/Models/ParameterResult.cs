namespace BenchProbability.Models;

/// <summary>
/// Parámetro estadístico teórico (media, varianza, desviación estándar, moda...).
/// Si el valor no existe matemáticamente, <see cref="Value"/> es nulo y
/// <see cref="Note"/> explica el motivo en español.
/// </summary>
public sealed class ParameterResult
{
    /// <summary>Nombre del parámetro en español, por ejemplo "Media (μ)".</summary>
    public string Name { get; init; } = string.Empty;

    /// <summary>Valor numérico; nulo cuando el parámetro no está definido.</summary>
    public double? Value { get; init; }

    /// <summary>Texto explicativo opcional, por ejemplo "No definida".</summary>
    public string? Note { get; init; }
}
