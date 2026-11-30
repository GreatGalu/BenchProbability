using System.Drawing;
using System.Windows.Forms;
using BenchProbability.Models;

namespace BenchProbability.Forms;

/// <summary>
/// Especificación de un campo de entrada: clave interna, etiqueta visible y valor inicial.
/// </summary>
internal sealed record FieldSpec(string Key, string Label, string Default);

/// <summary>
/// Estado de la interfaz de una pestaña de distribución: controles, casos guardados
/// y último resultado. Solo guarda referencias y datos de pantalla; no realiza cálculos.
/// </summary>
internal sealed class TabContext
{
    public TabContext(string distribution, TabPage page)
    {
        Distribution = distribution;
        Page = page;
    }

    /// <summary>Clave de distribución de la pestaña.</summary>
    public string Distribution { get; }

    /// <summary>Página del TabControl principal.</summary>
    public TabPage Page { get; }

    /// <summary>Cajas de texto por clave de campo.</summary>
    public Dictionary<string, TextBox> Fields { get; } = new();

    /// <summary>Etiquetas visibles por clave de campo, usadas en los mensajes de validación.</summary>
    public Dictionary<string, string> Labels { get; } = new();

    /// <summary>Ejercicios del JSON que corresponden a esta distribución, en el mismo orden que el ComboBox.</summary>
    public List<ExercisePreset> Presets { get; } = new();

    /// <summary>Casos guardados por el usuario en esta pestaña.</summary>
    public List<SavedCase> SavedCases { get; } = new();

    public SplitContainer Split { get; set; } = null!;
    public ComboBox ExerciseCombo { get; set; } = null!;
    public TextBox CaseName { get; set; } = null!;
    public CheckBox SaveToJson { get; set; } = null!;
    public DataGridView? IntervalGrid { get; set; }
    public ComboBox EventCombo { get; set; } = null!;
    public RichTextBox Steps { get; set; } = null!;
    public PictureBox Chart { get; set; } = null!;
    public PictureBox Comparison { get; set; } = null!;
    public Label ComparisonNote { get; set; } = null!;
    public ListBox SavedList { get; set; } = null!;

    /// <summary>Último caso calculado en la pestaña.</summary>
    public SolvedCase? Solved { get; set; }

    /// <summary>Imagen de la gráfica actual, usada por las exportaciones.</summary>
    public Bitmap? CurrentBitmap { get; set; }

    public void AddField(FieldSpec spec, TextBox box)
    {
        Fields[spec.Key] = box;
        Labels[spec.Key] = spec.Label;
    }

    public string LabelOf(string key) => Labels.TryGetValue(key, out string? text) ? text : key;
}
