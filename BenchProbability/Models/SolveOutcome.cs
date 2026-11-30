namespace BenchProbability.Models;

/// <summary>
/// Resultado de un despeje: valores finales y los pasos escritos en español.
/// </summary>
public sealed class SolveOutcome
{
    /// <summary>Valores numéricos resueltos, por nombre (por ejemplo "mu", "x", "nu", "p").</summary>
    public Dictionary<string, double> Values { get; } = new();

    /// <summary>Pasos del despeje, en el orden en que se realizaron.</summary>
    public List<string> Steps { get; } = new();
}
