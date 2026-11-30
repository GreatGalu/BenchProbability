namespace BenchProbability.Models;

/// <summary>
/// Ejercicio precargado leído desde Data/exercises.json.
/// Todas las propiedades son opcionales; cada distribución usa solo las suyas.
/// </summary>
public sealed class ExercisePreset
{
    /// <summary>Nombre visible del ejercicio en el ComboBox.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Clave de distribución: normal, chiSquare, fisher, binomial, hypergeometric o poisson.</summary>
    public string Distribution { get; set; } = string.Empty;

    public double? Mu { get; set; }
    public double? Sigma { get; set; }
    public double? ReferenceMin { get; set; }
    public double? ReferenceMax { get; set; }
    public List<IntervalPreset> Intervals { get; set; } = new();

    public int? Degrees { get; set; }
    public int? DegreesOne { get; set; }
    public int? DegreesTwo { get; set; }
    public double? X { get; set; }
    public int? SampleSize { get; set; }
    public double? SampleVariance { get; set; }
    public double? ReferenceVariance { get; set; }
    public double? VarianceOne { get; set; }
    public double? VarianceTwo { get; set; }

    public int? N { get; set; }
    public double? P { get; set; }
    public int? K { get; set; }
    public int? Population { get; set; }
    public int? Successes { get; set; }
    public int? Sample { get; set; }
    public double? Lambda { get; set; }
}

/// <summary>
/// Intervalo [a, b] dentro de un ejercicio precargado.
/// </summary>
public sealed class IntervalPreset
{
    public double A { get; set; }
    public double B { get; set; }
}

/// <summary>
/// Contenedor raíz del archivo Data/exercises.json.
/// </summary>
public sealed class ExerciseFile
{
    public List<ExercisePreset> Exercises { get; set; } = new();
}
