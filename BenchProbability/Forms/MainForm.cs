using System.Drawing;
using System.Drawing.Imaging;
using System.Globalization;
using System.Text.Json;
using System.Windows.Forms;
using BenchProbability.Models;
using BenchProbability.Services;

namespace BenchProbability.Forms;

/// <summary>
/// Eventos del formulario principal. Lee y valida las entradas, delega cálculos,
/// gráficas y exportación en Services/ y muestra los resultados.
/// No contiene fórmulas matemáticas ni código de dibujo.
/// </summary>
public partial class MainForm
{
    private readonly DistributionCalculatorService _calculator = new();
    private readonly ChartBuilderService _charts = new();
    private readonly ExcelExportService _excel = new();
    private readonly ExerciseRepositoryService _repository = new();
    private readonly NormalDistributionService _normal = new();
    private readonly ChiSquareDistributionService _chiSquare = new();
    private readonly FisherDistributionService _fisher = new();

    public MainForm()
    {
        InitializeComponent();
        Shown += (s, e) => OnFormShown();
    }

    // ═══════════════════════════════ INICIO ═══════════════════════════════

    private void OnFormShown()
    {
        ReloadExercises();
    }

    /// <summary>
    /// Ajusta el divisor al tamaño real del panel. Se llama cuando el panel cambia de tamaño,
    /// porque las pestañas no seleccionadas tienen ancho cero hasta mostrarse.
    /// </summary>
    private static void AdjustSplitDistance(SplitContainer split)
    {
        if (split.Width < 720)
        {
            return;
        }

        split.Panel1MinSize = 360;
        split.Panel2MinSize = 340;
        int available = split.Width - split.Panel2MinSize;
        split.SplitterDistance = Math.Clamp(split.Width * 52 / 100, split.Panel1MinSize, available);
    }

    /// <summary>Vuelve a leer Data/exercises.json y llena los ComboBox de cada pestaña.</summary>
    private void ReloadExercises()
    {
        List<ExercisePreset> all;
        try
        {
            all = _repository.Load();
        }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException)
        {
            ShowError("No se pudo leer Data/exercises.json: " + ex.Message);
            all = new List<ExercisePreset>();
        }

        foreach (var ctx in _tabs.Values)
        {
            ctx.Presets.Clear();
            ctx.ExerciseCombo.Items.Clear();
            foreach (var preset in all.Where(p => p.Distribution == ctx.Distribution))
            {
                ctx.Presets.Add(preset);
                ctx.ExerciseCombo.Items.Add(preset.Name);
            }

            if (ctx.ExerciseCombo.Items.Count > 0)
            {
                ctx.ExerciseCombo.SelectedIndex = 0;
            }
        }
    }

    // ═══════════════════════════════ EJERCICIOS Y EJEMPLOS ═══════════════════════════════

    private void OnLoadExercise(TabContext ctx)
    {
        int index = ctx.ExerciseCombo.SelectedIndex;
        if (index < 0 || index >= ctx.Presets.Count)
        {
            ShowValidation("Seleccione un ejercicio de la lista.");
            return;
        }

        ApplyPreset(ctx, ctx.Presets[index]);
        OnCalculate(ctx);
    }

    private void OnLoadExample(TabContext ctx)
    {
        if (ctx.Presets.Count == 0)
        {
            ShowValidation("No hay ejemplos en Data/exercises.json para esta distribución.");
            return;
        }

        ApplyPreset(ctx, ctx.Presets[0]);
        OnCalculate(ctx);
    }

    /// <summary>Copia los datos de un ejercicio a los campos de la pestaña.</summary>
    private void ApplyPreset(TabContext ctx, ExercisePreset preset)
    {
        OnClear(ctx, keepResults: false);

        switch (ctx.Distribution)
        {
            case "normal":
                SetNumber(ctx, "mu", preset.Mu);
                SetNumber(ctx, "sigma", preset.Sigma);
                SetNumber(ctx, "refMin", preset.ReferenceMin);
                SetNumber(ctx, "refMax", preset.ReferenceMax);
                SetIntervals(ctx, preset.Intervals);
                break;

            case "chiSquare":
                SetInteger(ctx, "degrees", preset.Degrees);
                SetNumber(ctx, "x", preset.X);
                SetInteger(ctx, "sampleSize", preset.SampleSize);
                SetNumber(ctx, "sampleVariance", preset.SampleVariance);
                SetNumber(ctx, "referenceVariance", preset.ReferenceVariance);
                break;

            case "fisher":
                SetInteger(ctx, "degreesOne", preset.DegreesOne);
                SetInteger(ctx, "degreesTwo", preset.DegreesTwo);
                SetNumber(ctx, "x", preset.X);
                SetNumber(ctx, "varianceOne", preset.VarianceOne);
                SetNumber(ctx, "varianceTwo", preset.VarianceTwo);
                break;

            case "binomial":
                SetInteger(ctx, "trials", preset.N);
                SetNumber(ctx, "p", preset.P);
                SetInteger(ctx, "k", preset.K);
                break;

            case "hypergeometric":
                SetInteger(ctx, "population", preset.Population);
                SetInteger(ctx, "successes", preset.Successes);
                SetInteger(ctx, "sample", preset.Sample);
                SetInteger(ctx, "k", preset.K);
                break;

            case "poisson":
                SetNumber(ctx, "lambda", preset.Lambda);
                SetInteger(ctx, "k", preset.K);
                break;
        }
    }

    // ═══════════════════════════════ CÁLCULO ═══════════════════════════════

    private void OnCalculate(TabContext ctx)
    {
        try
        {
            var input = BuildInput(ctx);
            var solved = _calculator.Calculate(input);
            ctx.Solved = solved;
            ctx.Steps.Text = StepTextService.Render(solved.Report);
            UpdateIntervalColumns(ctx, solved);
            RefreshChart(ctx);
        }
        catch (ArgumentException ex)
        {
            ShowValidation(ex.Message);
        }
        catch (FormatException ex)
        {
            ShowValidation(ex.Message);
        }
    }

    private void OnClear(TabContext ctx)
    {
        OnClear(ctx, keepResults: false);
    }

    /// <summary>Limpia campos, tabla de intervalos y resultados de la pestaña.</summary>
    private void OnClear(TabContext ctx, bool keepResults)
    {
        foreach (var box in ctx.Fields.Values)
        {
            box.Text = string.Empty;
        }

        ctx.IntervalGrid?.Rows.Clear();

        if (keepResults)
        {
            return;
        }

        ctx.Steps.Clear();
        ctx.Solved = null;
        ClearChart(ctx);
    }

    /// <summary>
    /// Lee todos los campos de la pestaña. Un campo vacío se entrega como null:
    /// es una incógnita que el solver puede despejar.
    /// </summary>
    private CalculationInput BuildInput(TabContext ctx)
    {
        var input = new CalculationInput
        {
            Distribution = ctx.Distribution,
            Mu = OptionalNumber(ctx, "mu"),
            Sigma = OptionalNumber(ctx, "sigma"),
            X = OptionalNumber(ctx, "x"),
            Probability = OptionalNumber(ctx, "probability"),
            ZValue = OptionalNumber(ctx, "z"),
            RefMin = OptionalNumber(ctx, "refMin"),
            RefMax = OptionalNumber(ctx, "refMax"),
            Degrees = OptionalInteger(ctx, "degrees"),
            DegreesOne = OptionalInteger(ctx, "degreesOne"),
            DegreesTwo = OptionalInteger(ctx, "degreesTwo"),
            SampleSize = OptionalInteger(ctx, "sampleSize"),
            SampleVariance = OptionalNumber(ctx, "sampleVariance"),
            ReferenceVariance = OptionalNumber(ctx, "referenceVariance"),
            VarianceOne = OptionalNumber(ctx, "varianceOne"),
            VarianceTwo = OptionalNumber(ctx, "varianceTwo"),
            Trials = OptionalInteger(ctx, "trials"),
            P = OptionalNumber(ctx, "p"),
            K = OptionalInteger(ctx, "k"),
            Population = OptionalInteger(ctx, "population"),
            Successes = OptionalInteger(ctx, "successes"),
            Sample = OptionalInteger(ctx, "sample"),
            Lambda = OptionalNumber(ctx, "lambda")
        };

        if (ctx.IntervalGrid is not null)
        {
            input.Intervals.AddRange(ReadIntervals(ctx, input.RefMin, input.RefMax));
        }

        return input;
    }

    /// <summary>Lee y valida la tabla de intervalos [a, b] de la Normal.</summary>
    private List<(double A, double B)> ReadIntervals(TabContext ctx, double? refMin, double? refMax)
    {
        var result = new List<(double A, double B)>();
        var grid = ctx.IntervalGrid!;

        for (int i = 0; i < grid.Rows.Count; i++)
        {
            var row = grid.Rows[i];
            if (row.IsNewRow) continue;

            string aText = Convert.ToString(row.Cells["colA"].Value) ?? string.Empty;
            string bText = Convert.ToString(row.Cells["colB"].Value) ?? string.Empty;

            if (!TryParseNumber(aText, out double a) || !TryParseNumber(bText, out double b))
            {
                throw new FormatException($"La fila {i + 1} de intervalos debe tener números en a y b.");
            }

            if (a > b)
            {
                throw new FormatException($"En la fila {i + 1} se cumple a > b. Debe ser a ≤ b.");
            }

            if ((refMin.HasValue && a < refMin.Value) || (refMax.HasValue && b > refMax.Value))
            {
                throw new FormatException(
                    $"El intervalo [{F(a)}, {F(b)}] de la fila {i + 1} está fuera del rango de referencia.");
            }

            result.Add((a, b));
        }

        return result;
    }

    /// <summary>Rellena z(a), z(b), P y % de cada fila de la tabla de intervalos.</summary>
    private void UpdateIntervalColumns(TabContext ctx, SolvedCase solved)
    {
        if (ctx.IntervalGrid is null || solved.Distribution != "normal")
        {
            return;
        }

        double mu = solved.Resolved["mu"];
        double sigma = solved.Resolved["sigma"];

        foreach (DataGridViewRow row in ctx.IntervalGrid.Rows)
        {
            if (row.IsNewRow) continue;

            string aText = Convert.ToString(row.Cells["colA"].Value) ?? string.Empty;
            string bText = Convert.ToString(row.Cells["colB"].Value) ?? string.Empty;
            if (!TryParseNumber(aText, out double a) || !TryParseNumber(bText, out double b) || a > b)
            {
                continue;
            }

            var result = _normal.CalculateInterval(a, b, mu, sigma);
            row.Cells["colZ1"].Value = F(result.Z1);
            row.Cells["colZ2"].Value = F(result.Z2);
            row.Cells["colP"].Value = P(result.Probability);
            row.Cells["colPct"].Value = Pct(result.Probability);
        }
    }

    // ═══════════════════════════════ GRÁFICA ═══════════════════════════════

    private void OnEventChanged(TabContext ctx)
    {
        RefreshChart(ctx);
    }

    private void OnIntervalSelectionChanged(TabContext ctx)
    {
        RefreshChart(ctx);
    }

    private void RefreshChart(TabContext ctx)
    {
        if (ctx.Solved is null)
        {
            return;
        }

        Bitmap bitmap;
        try
        {
            bitmap = BuildCurrentChart(ctx, ChartThemeMode.DarkUi);
        }
        catch (ArgumentException ex)
        {
            ShowValidation(ex.Message);
            return;
        }

        var previous = ctx.Chart.Image;
        ctx.Chart.Image = bitmap;
        previous?.Dispose();
        ctx.CurrentBitmap = bitmap;
    }

    private Bitmap BuildCurrentChart(TabContext ctx, ChartThemeMode theme, int width = 1200, int height = 700)
    {
        var solved = ctx.Solved!;
        var ev = EventFromIndex(ctx.EventCombo.SelectedIndex);
        var (a, b) = SelectedInterval(ctx);
        var summary = _calculator.GetEventSummary(solved, ev, a, b);

        string caption = $"{solved.ChartCaption}   ·   {summary.Label} = {P(summary.Probability)}  ({Pct(summary.Probability)})";
        return _charts.Build(solved, ev, caption, a, b, theme, width, height);
    }

    private void ClearChart(TabContext ctx)
    {
        var previous = ctx.Chart.Image;
        ctx.Chart.Image = null;
        previous?.Dispose();
        ctx.CurrentBitmap = null;
    }

    private (double? A, double? B) SelectedInterval(TabContext ctx)
    {
        if (ctx.IntervalGrid is null || ctx.IntervalGrid.SelectedRows.Count == 0)
        {
            return (null, null);
        }

        var row = ctx.IntervalGrid.SelectedRows[0];
        if (row.IsNewRow)
        {
            return (null, null);
        }

        string aText = Convert.ToString(row.Cells["colA"].Value) ?? string.Empty;
        string bText = Convert.ToString(row.Cells["colB"].Value) ?? string.Empty;
        if (TryParseNumber(aText, out double a) && TryParseNumber(bText, out double b) && a <= b)
        {
            return (a, b);
        }

        return (null, null);
    }

    private static ChartEvent EventFromIndex(int index)
    {
        return index switch
        {
            0 => ChartEvent.LeftTail,
            1 => ChartEvent.RightTail,
            _ => ChartEvent.Exact
        };
    }

    // ═══════════════════════════════ INTERVALOS (NORMAL) ═══════════════════════════════

    private void OnAddInterval(TabContext ctx)
    {
        if (ctx.IntervalGrid is null) return;

        int index = ctx.IntervalGrid.Rows.Add("", "", "", "", "", "");
        ctx.IntervalGrid.ClearSelection();
        ctx.IntervalGrid.Rows[index].Selected = true;
        ctx.IntervalGrid.CurrentCell = ctx.IntervalGrid.Rows[index].Cells["colA"];
        ctx.IntervalGrid.BeginEdit(true);
    }

    private void OnDeleteInterval(TabContext ctx)
    {
        if (ctx.IntervalGrid is null || ctx.IntervalGrid.SelectedRows.Count == 0) return;

        var row = ctx.IntervalGrid.SelectedRows[0];
        if (!row.IsNewRow)
        {
            ctx.IntervalGrid.Rows.Remove(row);
        }
    }

    private void SetIntervals(TabContext ctx, IEnumerable<IntervalPreset> intervals)
    {
        if (ctx.IntervalGrid is null) return;

        ctx.IntervalGrid.Rows.Clear();
        foreach (var interval in intervals)
        {
            ctx.IntervalGrid.Rows.Add(
                interval.A.ToString(CultureInfo.InvariantCulture),
                interval.B.ToString(CultureInfo.InvariantCulture),
                "", "", "", "");
        }
    }

    // ═══════════════════════════════ CASOS GUARDADOS ═══════════════════════════════

    private void OnSaveCase(TabContext ctx)
    {
        if (ctx.Solved is null)
        {
            ShowValidation("Calcule el caso antes de guardarlo.");
            return;
        }

        string name = ctx.CaseName.Text.Trim();
        if (name.Length == 0)
        {
            name = $"Caso {ctx.SavedCases.Count + 1}";
        }

        ctx.SavedCases.Add(new SavedCase { Name = name, Solved = ctx.Solved });
        ctx.SavedList.Items.Add(name);

        if (ctx.SaveToJson.Checked)
        {
            try
            {
                var input = BuildInput(ctx);
                _repository.Append(_repository.FromInput(input, name));
                ReloadExercises();
            }
            catch (Exception ex) when (ex is IOException or FormatException or ArgumentException or UnauthorizedAccessException or JsonException)
            {
                ShowError("No se pudo guardar en Data/exercises.json: " + ex.Message);
            }
        }

        ctx.CaseName.Clear();
        RefreshComparison(ctx);
    }

    private void OnRemoveCase(TabContext ctx)
    {
        int index = ctx.SavedList.SelectedIndex;
        if (index < 0 || index >= ctx.SavedCases.Count)
        {
            ShowValidation("Seleccione un caso de la lista para quitarlo.");
            return;
        }

        ctx.SavedCases.RemoveAt(index);
        ctx.SavedList.Items.RemoveAt(index);
        RefreshComparison(ctx);
    }

    private void RefreshComparison(TabContext ctx)
    {
        var previous = ctx.Comparison.Image;
        ctx.Comparison.Image = null;
        previous?.Dispose();

        if (ctx.SavedCases.Count == 0)
        {
            ctx.ComparisonNote.Text = "Guarde casos con «Guardar caso» para compararlos.";
            return;
        }

        if (ctx.SavedCases.Any(c => !c.Solved.IsContinuous))
        {
            ctx.ComparisonNote.Text = "La comparación gráfica está disponible para distribuciones continuas.";
            return;
        }

        try
        {
            ctx.Comparison.Image = _charts.BuildComparison(ctx.SavedCases, "Comparación de casos — " + ctx.Page.Text);
            ctx.ComparisonNote.Text = $"{ctx.SavedCases.Count} caso(s) superpuestos.";
        }
        catch (ArgumentException ex)
        {
            ctx.ComparisonNote.Text = ex.Message;
        }
    }

    // ═══════════════════════════════ TRANSFERENCIA DE ESTADÍSTICOS ═══════════════════════════════

    private void OnTransfer(TabContext ctx)
    {
        try
        {
            if (ctx.Distribution == "chiSquare")
            {
                int n = RequireInteger(ctx, "sampleSize");
                double s2 = RequireNumber(ctx, "sampleVariance");
                double sigma0Sq = RequireNumber(ctx, "referenceVariance");
                SetNumber(ctx, "x", _chiSquare.ComputeStatistic(n, s2, sigma0Sq));
            }
            else if (ctx.Distribution == "fisher")
            {
                double s1 = RequireNumber(ctx, "varianceOne");
                double s2 = RequireNumber(ctx, "varianceTwo");
                SetNumber(ctx, "x", _fisher.ComputeStatistic(s1, s2));
            }

            OnCalculate(ctx);
        }
        catch (ArgumentException ex)
        {
            ShowValidation(ex.Message);
        }
        catch (FormatException ex)
        {
            ShowValidation(ex.Message);
        }
    }

    // ═══════════════════════════════ EXPORTACIÓN ═══════════════════════════════

    private void OnExportExcel(TabContext ctx)
    {
        if (ctx.Solved is null || ctx.CurrentBitmap is null)
        {
            ShowValidation("Calcule el caso antes de exportar.");
            return;
        }

        using var dialog = new SaveFileDialog
        {
            Title = "Exportar a Excel",
            Filter = "Libro de Excel (*.xlsx)|*.xlsx",
            FileName = $"BenchProbability_{ctx.Distribution}_{DateTime.Now:yyyyMMdd_HHmm}.xlsx"
        };
        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        try
        {
            _excel.Export(
                dialog.FileName,
                ctx.Solved.Report,
                (theme, width, height) => BuildCurrentChart(ctx, theme, width, height),
                StepTextService.Render(ctx.Solved.Report),
                ctx.Solved.ChartTitle);
            ShowInfo("El archivo de Excel se exportó correctamente.");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            ShowError("No se pudo exportar: " + ex.Message);
        }
    }

    private void OnSavePng(TabContext ctx)
    {
        if (ctx.Solved is null || ctx.CurrentBitmap is null)
        {
            ShowValidation("Calcule el caso antes de guardar la gráfica.");
            return;
        }

        DialogResult choice = MessageBox.Show(
            this,
            "¿Deseas exportar la gráfica con fondo blanco (ideal para reportes e impresión)? Selecciona 'No' para conservar el tema oscuro.",
            "Guardar gráfica",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question);

        ChartThemeMode theme = choice == DialogResult.Yes
            ? ChartThemeMode.LightExport
            : ChartThemeMode.DarkUi;

        using var dialog = new SaveFileDialog
        {
            Title = "Guardar gráfica",
            Filter = "Imagen PNG (*.png)|*.png",
            FileName = $"BenchProbability_{ctx.Distribution}_{DateTime.Now:yyyyMMdd_HHmm}.png"
        };
        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        try
        {
            using var bitmap = BuildCurrentChart(ctx, theme);
            bitmap.Save(dialog.FileName, ImageFormat.Png);
            ShowInfo("La gráfica se guardó correctamente.");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Runtime.InteropServices.ExternalException)
        {
            ShowError("No se pudo guardar la gráfica: " + ex.Message);
        }
    }

    // ═══════════════════════════════ ENTRADA Y VALIDACIÓN ═══════════════════════════════

    private static bool TryParseNumber(string text, out double value)
    {
        string normalized = (text ?? string.Empty).Trim().Replace(',', '.');
        return double.TryParse(normalized, NumberStyles.Float, CultureInfo.InvariantCulture, out value);
    }

    private double? OptionalNumber(TabContext ctx, string key)
    {
        if (!ctx.Fields.TryGetValue(key, out var box)) return null;

        string text = box.Text.Trim();
        if (text.Length == 0) return null;

        if (TryParseNumber(text, out double value)) return value;
        throw new FormatException($"Ingrese un número válido para {ctx.LabelOf(key)}.");
    }

    private int? OptionalInteger(TabContext ctx, string key)
    {
        if (!ctx.Fields.TryGetValue(key, out var box)) return null;

        string text = box.Text.Trim();
        if (text.Length == 0) return null;

        if (int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out int value)) return value;
        throw new FormatException($"Ingrese un número entero válido para {ctx.LabelOf(key)}.");
    }

    private double RequireNumber(TabContext ctx, string key)
    {
        return OptionalNumber(ctx, key) ?? throw new FormatException($"Ingrese un valor para {ctx.LabelOf(key)}.");
    }

    private int RequireInteger(TabContext ctx, string key)
    {
        return OptionalInteger(ctx, key) ?? throw new FormatException($"Ingrese un entero para {ctx.LabelOf(key)}.");
    }

    private static void SetText(TabContext ctx, string key, string text)
    {
        if (ctx.Fields.TryGetValue(key, out var box))
        {
            box.Text = text;
        }
    }

    private static void SetNumber(TabContext ctx, string key, double? value)
    {
        SetText(ctx, key, value?.ToString(CultureInfo.InvariantCulture) ?? string.Empty);
    }

    private static void SetInteger(TabContext ctx, string key, int? value)
    {
        SetText(ctx, key, value?.ToString(CultureInfo.InvariantCulture) ?? string.Empty);
    }

    private static void ShowValidation(string message)
    {
        MessageBox.Show(message, "Datos no válidos", MessageBoxButtons.OK, MessageBoxIcon.Warning);
    }

    private static void ShowError(string message)
    {
        MessageBox.Show(message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
    }

    private static void ShowInfo(string message)
    {
        MessageBox.Show(message, "BenchProbability", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    private static string F(double value) => ReportFormatService.Number(value);

    private static string P(double value) => ReportFormatService.Probability(value);

    private static string Pct(double value) => ReportFormatService.Percent(value);
}
