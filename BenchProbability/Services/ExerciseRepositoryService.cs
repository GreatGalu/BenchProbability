using System.Text.Json;
using BenchProbability.Models;

namespace BenchProbability.Services;

/// <summary>
/// Lee y escribe los ejercicios precargados en Data/exercises.json.
/// No conoce ninguna interfaz gráfica.
/// </summary>
public sealed class ExerciseRepositoryService
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNameCaseInsensitive = true,
        WriteIndented = true,
        PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
    };

    /// <summary>Ruta del archivo dentro de la carpeta de salida de la aplicación.</summary>
    public string FilePath { get; }

    public ExerciseRepositoryService()
    {
        FilePath = Path.Combine(AppContext.BaseDirectory, "Data", "exercises.json");
    }

    /// <summary>Carga todos los ejercicios. Si el archivo no existe, devuelve una lista vacía.</summary>
    public List<ExercisePreset> Load()
    {
        if (!File.Exists(FilePath))
        {
            return new List<ExercisePreset>();
        }

        string json = File.ReadAllText(FilePath);
        var file = JsonSerializer.Deserialize<ExerciseFile>(json, Options);
        return file?.Exercises ?? new List<ExercisePreset>();
    }

    /// <summary>
    /// Convierte los datos ingresados en pantalla en un ejercicio listo para guardar en el JSON.
    /// </summary>
    public ExercisePreset FromInput(CalculationInput input, string name)
    {
        return new ExercisePreset
        {
            Name = name,
            Distribution = input.Distribution,
            Mu = input.Mu,
            Sigma = input.Sigma,
            ReferenceMin = input.RefMin,
            ReferenceMax = input.RefMax,
            Intervals = input.Intervals.Select(i => new IntervalPreset { A = i.A, B = i.B }).ToList(),
            Degrees = input.Degrees,
            DegreesOne = input.DegreesOne,
            DegreesTwo = input.DegreesTwo,
            X = input.X,
            SampleSize = input.SampleSize,
            SampleVariance = input.SampleVariance,
            ReferenceVariance = input.ReferenceVariance,
            VarianceOne = input.VarianceOne,
            VarianceTwo = input.VarianceTwo,
            N = input.Trials,
            P = input.P,
            K = input.K,
            Population = input.Population,
            Successes = input.Successes,
            Sample = input.Sample,
            Lambda = input.Lambda
        };
    }

    /// <summary>Agrega un ejercicio al archivo JSON, conservando los existentes.</summary>
    public void Append(ExercisePreset exercise)
    {
        if (string.IsNullOrWhiteSpace(exercise.Name))
        {
            throw new ArgumentException("El ejercicio debe tener un nombre.");
        }

        var exercises = Load();
        exercises.Add(exercise);

        string? directory = Path.GetDirectoryName(FilePath);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        string json = JsonSerializer.Serialize(new ExerciseFile { Exercises = exercises }, Options);
        File.WriteAllText(FilePath, json);
    }
}
