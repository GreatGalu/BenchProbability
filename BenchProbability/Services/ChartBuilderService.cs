using System.Drawing;
using BenchProbability.Models;

namespace BenchProbability.Services;

/// <summary>
/// Traduce un <see cref="SolvedCase"/> y el evento seleccionado en una gráfica.
/// Decide qué resaltar; el dibujo real lo hace <see cref="ChartRenderService"/>.
/// </summary>
public sealed class ChartBuilderService
{
    private readonly ChartRenderService _renderer = new();
    private static readonly Func<double, double> ZeroDensity = _ => 0.0;

    /// <summary>
    /// Construye la gráfica de un caso. Si se dan <paramref name="intervalA"/> y
    /// <paramref name="intervalB"/>, sombrea ese intervalo; si no, sombrea según el evento.
    /// </summary>
    public Bitmap Build(
        SolvedCase solved,
        ChartEvent ev,
        string caption,
        double? intervalA = null,
        double? intervalB = null,
        ChartThemeMode theme = ChartThemeMode.DarkUi,
        int width = 1200,
        int height = 700)
    {
        if (solved.IsContinuous)
        {
            double? from = null;
            double? to = null;

            if (intervalA.HasValue && intervalB.HasValue)
            {
                from = intervalA.Value;
                to = intervalB.Value;
            }
            else if (solved.EventX.HasValue)
            {
                double x = solved.EventX.Value;
                switch (ev)
                {
                    case ChartEvent.LeftTail:
                        to = x;
                        break;
                    case ChartEvent.RightTail:
                        from = x;
                        break;
                    default:
                        from = x;
                        to = x;
                        break;
                }
            }

            return _renderer.RenderContinuous(
                solved.Density ?? ZeroDensity,
                solved.XMin,
                solved.XMax,
                from,
                to,
                solved.Mean,
                solved.ChartTitle,
                caption,
                width,
                height,
                theme);
        }

        int? highlightFrom = null;
        int? highlightTo = null;
        if (solved.EventK.HasValue)
        {
            int k = solved.EventK.Value;
            int first = solved.DiscreteFirst;
            int last = first + solved.Masses.Length - 1;

            switch (ev)
            {
                case ChartEvent.LeftTail:
                    highlightFrom = first;
                    highlightTo = k;
                    break;
                case ChartEvent.RightTail:
                    highlightFrom = k;
                    highlightTo = last;
                    break;
                default:
                    highlightFrom = k;
                    highlightTo = k;
                    break;
            }
        }

        return _renderer.RenderDiscrete(
            solved.DiscreteFirst,
            solved.Masses,
            highlightFrom,
            highlightTo,
            solved.ChartTitle,
            caption,
            width,
            height,
            theme);
    }

    /// <summary>
    /// Superpone las curvas de varios casos continuos guardados.
    /// </summary>
    public Bitmap BuildComparison(
        IReadOnlyList<SavedCase> cases,
        string title,
        ChartThemeMode theme = ChartThemeMode.DarkUi,
        int width = 1200,
        int height = 700)
    {
        if (cases.Count == 0)
        {
            throw new ArgumentException("No hay casos guardados para comparar.");
        }

        if (cases.Any(c => !c.Solved.IsContinuous))
        {
            throw new ArgumentException("La comparación gráfica de casos solo está disponible para distribuciones continuas.");
        }

        double xMin = cases.Min(c => c.Solved.XMin);
        double xMax = cases.Max(c => c.Solved.XMax);

        var series = cases
            .Select(c => (Legend: c.Name, Density: c.Solved.Density ?? ZeroDensity))
            .ToList();

        return _renderer.RenderComparison(series, xMin, xMax, title, width, height, theme);
    }
}
