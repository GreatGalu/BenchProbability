namespace BenchProbability.Models;

/// <summary>
/// Caso guardado por el usuario para compararlo en la pestaña de comparación de casos.
/// </summary>
public sealed class SavedCase
{
    /// <summary>Nombre que el usuario asignó al caso.</summary>
    public string Name { get; init; } = string.Empty;

    /// <summary>Resultado completo del caso guardado.</summary>
    public SolvedCase Solved { get; init; } = new();
}
