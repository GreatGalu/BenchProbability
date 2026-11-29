using System.Globalization;

namespace BenchProbability.Services;

/// <summary>
/// Utilidades de formato numérico compartidas por los reportes de las distribuciones.
/// </summary>
public static class ReportFormatService
{
    /// <summary>Formatea un número con hasta 6 cifras decimales, sin ceros sobrantes.</summary>
    public static string Number(double value)
    {
        return value.ToString("0.######", CultureInfo.InvariantCulture);
    }

    /// <summary>Formatea una probabilidad a 6 cifras decimales.</summary>
    public static string Probability(double value)
    {
        return value.ToString("0.000000", CultureInfo.InvariantCulture);
    }

    /// <summary>Formatea una probabilidad como porcentaje a 4 cifras decimales.</summary>
    public static string Percent(double value)
    {
        return (value * 100.0).ToString("0.0000", CultureInfo.InvariantCulture) + " %";
    }
}
