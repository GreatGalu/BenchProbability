#nullable enable
using System.Drawing;
using System.Windows.Forms;

namespace BenchProbability.Forms;

/// <summary>
/// Diseño visual del formulario principal: pestañas, paneles divididos, controles y paleta.
/// Solo construye la interfaz y conecta los eventos con MainForm.cs; no contiene lógica
/// matemática ni de dibujo.
/// </summary>
public partial class MainForm : Form
{
    // ───────────── Paleta "Graphite & Sage" (60-30-10) ─────────────
    private static readonly Color ColorBackground = Color.FromArgb(18, 19, 20);       // #121314 (60% fondo principal)
    private static readonly Color ColorPanel = Color.FromArgb(27, 29, 31);            // #1B1D1F (30% paneles y barras)
    private static readonly Color ColorSurface = Color.FromArgb(16, 17, 18);          // #101112 (inputs, pasos y gráfica)
    private static readonly Color ColorBorder = Color.FromArgb(46, 50, 54);           // #2E3236 (bordes sutiles y cuadrícula)
    private static readonly Color ColorText = Color.FromArgb(243, 244, 246);          // #F3F4F6 (texto principal)
    private static readonly Color ColorMuted = Color.FromArgb(156, 163, 175);         // #9CA3AF (etiquetas secundarias)
    private static readonly Color ColorAccent = Color.FromArgb(221, 226, 198);        // #DDE2C6 (10% acento principal)
    private static readonly Color ColorButtonSecondary = Color.FromArgb(35, 38, 41);  // #232629 (botones secundarios)
    private static readonly Color ColorHoverSecondary = Color.FromArgb(46, 50, 54);   // #2E3236 (hover secundario)
    private static readonly Color ColorHoverAccent = Color.FromArgb(232, 236, 212);   // #E8ECD4 (hover primario)
    private static readonly Color ColorGridSelection = Color.FromArgb(44, 48, 42);    // #2C302A (fila seleccionada)

    private readonly Dictionary<string, TabContext> _tabs = new();
    private TabControl _tabControl = null!;

    private void InitializeComponent()
    {
        SuspendLayout();

        Text = "BenchProbability — Calculadora de distribuciones de probabilidad";
        ClientSize = new Size(1280, 820);
        MinimumSize = new Size(1080, 720);
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Segoe UI", 9F);
        BackColor = ColorBackground;
        ForeColor = ColorText;

        _tabControl = new TabControl
        {
            Dock = DockStyle.Fill,
            Font = new Font("Segoe UI Semibold", 9.5F),
            Padding = new Point(16, 6),
            DrawMode = TabDrawMode.OwnerDrawFixed,
            BackColor = ColorPanel
        };
        _tabControl.DrawItem += OnDrawTab;

        // La Distribución Normal es la primera pestaña y la activa por defecto.
        BuildNormalTab();
        BuildChiSquareTab();
        BuildFisherTab();
        BuildBinomialTab();
        BuildHypergeometricTab();
        BuildPoissonTab();

        Controls.Add(_tabControl);
        ResumeLayout(false);
    }

    private void OnDrawTab(object? sender, DrawItemEventArgs e)
    {
        var tabs = (TabControl)sender!;
        bool selected = (e.State & DrawItemState.Selected) == DrawItemState.Selected;
        using var brush = new SolidBrush(ColorPanel);
        e.Graphics.FillRectangle(brush, e.Bounds);

        TextRenderer.DrawText(
            e.Graphics,
            tabs.TabPages[e.Index].Text,
            tabs.Font,
            e.Bounds,
            selected ? ColorAccent : ColorMuted,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);

        if (selected)
        {
            using var indicatorBrush = new SolidBrush(ColorAccent);
            e.Graphics.FillRectangle(indicatorBrush, e.Bounds.Left, e.Bounds.Bottom - 3, e.Bounds.Width, 3);
        }
    }

    // ═══════════════════════════════ PESTAÑAS CONTINUAS ═══════════════════════════════

    private void BuildNormalTab()
    {
        BuildDistributionTab(
            distribution: "normal",
            title: "Normal",
            mainFields: new[]
            {
                new FieldSpec("mu", "Media μ", "170"),
                new FieldSpec("sigma", "Desviación estándar σ", "30"),
                new FieldSpec("refMin", "Referencia x mín", "130"),
                new FieldSpec("refMax", "Referencia x máx", "240"),
                new FieldSpec("x", "Valor x (opcional)", ""),
                new FieldSpec("probability", "P(X ≤ x) (opcional)", ""),
                new FieldSpec("z", "Z (opcional)", "")
            },
            auxFields: Array.Empty<FieldSpec>(),
            auxTitle: string.Empty,
            transferText: string.Empty,
            exampleText: "Cargar ejemplo del profe",
            includeIntervals: true);
    }

    private void BuildChiSquareTab()
    {
        BuildDistributionTab(
            distribution: "chiSquare",
            title: "Chi-Cuadrada",
            mainFields: new[]
            {
                new FieldSpec("degrees", "Grados de libertad ν", "10"),
                new FieldSpec("x", "Valor x (opcional)", "18.307"),
                new FieldSpec("probability", "P(χ² ≤ x) (opcional)", "")
            },
            auxFields: new[]
            {
                new FieldSpec("sampleSize", "Tamaño de muestra n", ""),
                new FieldSpec("sampleVariance", "Varianza muestral S²", ""),
                new FieldSpec("referenceVariance", "Varianza de referencia σ₀²", "")
            },
            auxTitle: "Estadístico auxiliar χ² = (n − 1)·S² / σ₀²",
            transferText: "Calcular χ² y transferir a x",
            exampleText: "Cargar ejemplo",
            includeIntervals: false);
    }

    private void BuildFisherTab()
    {
        BuildDistributionTab(
            distribution: "fisher",
            title: "F de Fisher-Snedecor",
            mainFields: new[]
            {
                new FieldSpec("degreesOne", "Grados de libertad ν₁", "5"),
                new FieldSpec("degreesTwo", "Grados de libertad ν₂", "10"),
                new FieldSpec("x", "Valor x (opcional)", "2.5"),
                new FieldSpec("probability", "P(F ≤ x) (opcional)", "")
            },
            auxFields: new[]
            {
                new FieldSpec("varianceOne", "Varianza muestral S₁²", ""),
                new FieldSpec("varianceTwo", "Varianza muestral S₂²", "")
            },
            auxTitle: "Estadístico auxiliar F = S₁² / S₂²",
            transferText: "Calcular F y transferir a x",
            exampleText: "Cargar ejemplo",
            includeIntervals: false);
    }

    // ═══════════════════════════════ CONSTRUCCIÓN COMÚN ═══════════════════════════════

    /// <summary>
    /// Construye una pestaña completa: panel izquierdo (entradas, ejercicios, paso a paso)
    /// y panel derecho (gráficas, comparación y exportación).
    /// </summary>
    private void BuildDistributionTab(
        string distribution,
        string title,
        IReadOnlyList<FieldSpec> mainFields,
        IReadOnlyList<FieldSpec> auxFields,
        string auxTitle,
        string transferText,
        string exampleText,
        bool includeIntervals)
    {
        var page = new TabPage(title)
        {
            BackColor = ColorBackground,
            ForeColor = ColorText,
            Padding = new Padding(6)
        };
        var ctx = new TabContext(distribution, page);
        _tabs[distribution] = ctx;

        var inputs = CreateInputGrid();
        foreach (var spec in mainFields)
        {
            AddInput(ctx, inputs, spec);
        }

        var parts = new List<(Control Control, RowStyle Style)>
        {
            (BuildTopBar(ctx), new RowStyle(SizeType.AutoSize)),
            (inputs, new RowStyle(SizeType.AutoSize))
        };

        if (auxFields.Count > 0)
        {
            var auxGrid = CreateInputGrid();
            foreach (var spec in auxFields)
            {
                AddInput(ctx, auxGrid, spec);
            }

            var transfer = CreateButton(transferText, (s, e) => OnTransfer(ctx));
            AddFullWidth(auxGrid, transfer);
            parts.Add((CreateGroup(auxTitle, auxGrid), new RowStyle(SizeType.AutoSize)));
        }

        parts.Add((BuildActionRow(ctx, exampleText), new RowStyle(SizeType.AutoSize)));

        if (includeIntervals)
        {
            parts.Add((BuildIntervalPanel(ctx), new RowStyle(SizeType.Percent, 34F)));
        }

        parts.Add((CreateStepsCaption(), new RowStyle(SizeType.AutoSize)));
        parts.Add((CreateSteps(ctx), new RowStyle(SizeType.Percent, includeIntervals ? 66F : 100F)));

        var left = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = parts.Count,
            BackColor = ColorPanel,
            BorderStyle = BorderStyle.None,
            Padding = new Padding(6)
        };
        left.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        for (int i = 0; i < parts.Count; i++)
        {
            left.RowStyles.Add(parts[i].Style);
            left.Controls.Add(parts[i].Control, 0, i);
        }

        var split = new SplitContainer
        {
            Dock = DockStyle.Fill,
            Orientation = Orientation.Vertical,
            BorderStyle = BorderStyle.None,
            BackColor = ColorBackground
        };
        split.SizeChanged += (s, e) => AdjustSplitDistance(split);
        split.Panel1.BackColor = ColorPanel;
        split.Panel2.BackColor = ColorPanel;
        split.Panel1.Controls.Add(left);
        split.Panel2.Controls.Add(BuildRightPanel(ctx));
        ctx.Split = split;

        page.Controls.Add(split);
        _tabControl.TabPages.Add(page);
    }

    private Control BuildTopBar(TabContext ctx)
    {
        var bar = new TableLayoutPanel
        {
            AutoSize = true,
            ColumnCount = 2,
            BackColor = ColorPanel,
            BorderStyle = BorderStyle.None,
            Margin = new Padding(0, 0, 0, 6)
        };
        bar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        bar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

        ctx.ExerciseCombo = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            Dock = DockStyle.Fill,
            BackColor = ColorPanel,
            ForeColor = ColorText,
            FlatStyle = FlatStyle.Flat,
            Margin = new Padding(0, 4, 6, 4)
        };
        bar.Controls.Add(ctx.ExerciseCombo, 0, 0);
        bar.Controls.Add(CreateButton("Cargar ejercicio", (s, e) => OnLoadExercise(ctx)), 1, 0);

        ctx.CaseName = new TextBox
        {
            Dock = DockStyle.Fill,
            BackColor = ColorSurface,
            ForeColor = ColorText,
            BorderStyle = BorderStyle.FixedSingle,
            Margin = new Padding(0, 4, 6, 4)
        };
        bar.Controls.Add(ctx.CaseName, 0, 1);
        bar.Controls.Add(CreateButton("Guardar caso", (s, e) => OnSaveCase(ctx)), 1, 1);

        ctx.SaveToJson = new CheckBox
        {
            Text = "Agregar también a Data/exercises.json",
            AutoSize = true,
            ForeColor = ColorMuted,
            BackColor = ColorPanel,
            Margin = new Padding(0, 2, 0, 4)
        };
        bar.Controls.Add(ctx.SaveToJson, 0, 2);
        bar.SetColumnSpan(ctx.SaveToJson, 2);
        return bar;
    }

    private void AddInput(TabContext ctx, TableLayoutPanel grid, FieldSpec spec)
    {
        int row = grid.RowCount;
        grid.RowCount = row + 1;

        grid.Controls.Add(new Label
        {
            Text = spec.Label,
            AutoSize = true,
            ForeColor = ColorMuted,
            Anchor = AnchorStyles.Left,
            Margin = new Padding(6, 8, 6, 4)
        }, 0, row);

        var box = new TextBox
        {
            Text = spec.Default,
            Width = 220,
            BackColor = ColorSurface,
            ForeColor = ColorText,
            BorderStyle = BorderStyle.FixedSingle,
            Anchor = AnchorStyles.Left,
            Margin = new Padding(3, 4, 3, 4)
        };
        grid.Controls.Add(box, 1, row);
        ctx.AddField(spec, box);
    }

    private Control BuildActionRow(TabContext ctx, string exampleText)
    {
        return CreateButtonRow(
            CreatePrimaryButton("Calcular", (s, e) => OnCalculate(ctx)),
            CreateButton(exampleText, (s, e) => OnLoadExample(ctx)),
            CreateButton("Limpiar", (s, e) => OnClear(ctx)));
    }

    private Control BuildIntervalPanel(TabContext ctx)
    {
        var grid = new DataGridView
        {
            Dock = DockStyle.Fill,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            AllowUserToResizeRows = false,
            RowHeadersVisible = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            MultiSelect = false,
            EditMode = DataGridViewEditMode.EditOnEnter,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            BackgroundColor = ColorSurface,
            BorderStyle = BorderStyle.None,
            GridColor = ColorBorder,
            ForeColor = ColorText,
            ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize,
            DefaultCellStyle = new DataGridViewCellStyle
            {
                BackColor = ColorBackground,
                ForeColor = ColorText,
                SelectionBackColor = ColorGridSelection,
                SelectionForeColor = ColorAccent,
                Alignment = DataGridViewContentAlignment.MiddleLeft
            },
            ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
            {
                BackColor = ColorPanel,
                ForeColor = ColorAccent,
                SelectionBackColor = ColorPanel,
                SelectionForeColor = ColorAccent,
                Font = new Font("Segoe UI Semibold", 9F, FontStyle.Bold)
            },
            EnableHeadersVisualStyles = false
        };

        grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "colA", HeaderText = "a (desde)" });
        grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "colB", HeaderText = "b (hasta)" });
        grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "colZ1", HeaderText = "z(a)", ReadOnly = true });
        grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "colZ2", HeaderText = "z(b)", ReadOnly = true });
        grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "colP", HeaderText = "P(a ≤ X ≤ b)", ReadOnly = true });
        grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "colPct", HeaderText = "%", ReadOnly = true });

        grid.SelectionChanged += (s, e) => OnIntervalSelectionChanged(ctx);
        ctx.IntervalGrid = grid;

        var panel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            BackColor = ColorPanel,
            BorderStyle = BorderStyle.None
        };
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        panel.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        panel.Controls.Add(grid, 0, 0);
        panel.Controls.Add(CreateButtonRow(
            CreateButton("Agregar intervalo", (s, e) => OnAddInterval(ctx)),
            CreateButton("Eliminar seleccionado", (s, e) => OnDeleteInterval(ctx))), 0, 1);
        return panel;
    }

    private static Label CreateStepsCaption()
    {
        return new Label
        {
            Text = "Desarrollo paso a paso",
            AutoSize = true,
            ForeColor = ColorText,
            Font = new Font("Segoe UI Semibold", 9.5F),
            Margin = new Padding(6, 8, 6, 2)
        };
    }

    private static RichTextBox CreateSteps(TabContext ctx)
    {
        var box = new RichTextBox
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            Font = new Font("Consolas", 10F),
            BackColor = ColorSurface,
            ForeColor = ColorText,
            BorderStyle = BorderStyle.None,
            WordWrap = false,
            ScrollBars = RichTextBoxScrollBars.Both
        };
        ctx.Steps = box;
        return box;
    }

    private Control BuildRightPanel(TabContext ctx)
    {
        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            BackColor = ColorPanel,
            BorderStyle = BorderStyle.None,
            Padding = new Padding(6)
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        ctx.EventCombo = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            Width = 360,
            BackColor = ColorPanel,
            ForeColor = ColorText,
            FlatStyle = FlatStyle.Flat,
            Margin = new Padding(4, 4, 4, 4)
        };
        ctx.EventCombo.Items.AddRange(new object[]
        {
            "Cola izquierda: P(X ≤ x) / P(X ≤ k)",
            "Cola derecha: P(X ≥ x) / P(X ≥ k)",
            "Exacto o intervalo: f(x), P(X = k) o [a, b]"
        });
        ctx.EventCombo.SelectedIndex = 0;
        ctx.EventCombo.SelectedIndexChanged += (s, e) => OnEventChanged(ctx);

        var eventRow = new FlowLayoutPanel
        {
            AutoSize = true,
            WrapContents = false,
            BackColor = ColorPanel
        };
        eventRow.Controls.Add(new Label
        {
            Text = "Evento a graficar:",
            AutoSize = true,
            ForeColor = ColorMuted,
            Margin = new Padding(4, 8, 4, 0)
        });
        eventRow.Controls.Add(ctx.EventCombo);
        layout.Controls.Add(eventRow, 0, 0);

        layout.Controls.Add(BuildChartTabs(ctx), 0, 1);

        layout.Controls.Add(CreateButtonRow(
            CreateButton("Exportar a Excel (.xlsx)", (s, e) => OnExportExcel(ctx)),
            CreateButton("Guardar gráfica (.png)", (s, e) => OnSavePng(ctx))), 0, 2);
        return layout;
    }

    private Control BuildChartTabs(TabContext ctx)
    {
        var tabs = new TabControl
        {
            Dock = DockStyle.Fill,
            DrawMode = TabDrawMode.OwnerDrawFixed,
            Font = new Font("Segoe UI Semibold", 9F),
            Padding = new Point(12, 4),
            BackColor = ColorPanel
        };
        tabs.DrawItem += OnDrawTab;

        var chartPage = new TabPage("Gráfica del cálculo") { BackColor = ColorSurface };
        ctx.Chart = new PictureBox
        {
            Dock = DockStyle.Fill,
            SizeMode = PictureBoxSizeMode.Zoom,
            BackColor = ColorSurface
        };
        chartPage.Controls.Add(ctx.Chart);

        var comparePage = new TabPage("Comparación de casos") { BackColor = ColorPanel };
        var compareLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            BackColor = ColorPanel,
            BorderStyle = BorderStyle.None
        };
        compareLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        compareLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 24F));
        compareLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        compareLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 76F));

        ctx.SavedList = new ListBox
        {
            Dock = DockStyle.Fill,
            BackColor = ColorSurface,
            ForeColor = ColorText,
            BorderStyle = BorderStyle.None
        };
        ctx.ComparisonNote = new Label
        {
            AutoSize = true,
            ForeColor = ColorMuted,
            Margin = new Padding(8, 8, 4, 4)
        };
        var removeRow = new FlowLayoutPanel
        {
            AutoSize = true,
            WrapContents = false,
            BackColor = ColorPanel,
            BorderStyle = BorderStyle.None
        };
        removeRow.Controls.Add(CreateButton("Quitar caso seleccionado", (s, e) => OnRemoveCase(ctx)));
        removeRow.Controls.Add(ctx.ComparisonNote);

        ctx.Comparison = new PictureBox
        {
            Dock = DockStyle.Fill,
            SizeMode = PictureBoxSizeMode.Zoom,
            BackColor = ColorSurface
        };

        compareLayout.Controls.Add(ctx.SavedList, 0, 0);
        compareLayout.Controls.Add(removeRow, 0, 1);
        compareLayout.Controls.Add(ctx.Comparison, 0, 2);
        comparePage.Controls.Add(compareLayout);

        tabs.TabPages.Add(chartPage);
        tabs.TabPages.Add(comparePage);
        return tabs;
    }

    // ═══════════════════════════════ AYUDANTES DE CONSTRUCCIÓN ═══════════════════════════════

    private static TableLayoutPanel CreateInputGrid()
    {
        var grid = new TableLayoutPanel
        {
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 2,
            Dock = DockStyle.Top,
            BackColor = ColorPanel,
            BorderStyle = BorderStyle.None,
            Padding = new Padding(4)
        };
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        return grid;
    }

    private static void AddFullWidth(TableLayoutPanel grid, Control control)
    {
        int row = grid.RowCount;
        grid.RowCount = row + 1;
        grid.Controls.Add(control, 0, row);
        grid.SetColumnSpan(control, 2);
    }

    private static GroupBox CreateGroup(string title, Control content)
    {
        var group = new GroupBox
        {
            Text = title,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Dock = DockStyle.Top,
            ForeColor = ColorMuted,
            BackColor = ColorPanel,
            Padding = new Padding(8),
            Font = new Font("Segoe UI Semibold", 9F),
            Margin = new Padding(0, 8, 0, 8)
        };
        group.Controls.Add(content);
        return group;
    }

    private static FlowLayoutPanel CreateButtonRow(params Control[] buttons)
    {
        var row = new FlowLayoutPanel
        {
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            WrapContents = false,
            BackColor = ColorPanel,
            BorderStyle = BorderStyle.None,
            Margin = new Padding(0, 6, 0, 6)
        };
        row.Controls.AddRange(buttons);
        return row;
    }

    private static Button CreatePrimaryButton(string text, EventHandler onClick)
    {
        var button = new Button
        {
            Text = text,
            AutoSize = true,
            Height = 32,
            Padding = new Padding(14, 0, 14, 0),
            FlatStyle = FlatStyle.Flat,
            BackColor = ColorAccent,
            ForeColor = ColorBackground,
            Font = new Font("Segoe UI", 9F, FontStyle.Bold),
            Cursor = Cursors.Hand,
            Margin = new Padding(0, 0, 8, 0)
        };
        button.FlatAppearance.BorderSize = 0;
        button.FlatAppearance.MouseOverBackColor = ColorHoverAccent;
        button.Click += onClick;
        return button;
    }

    private static Button CreateButton(string text, EventHandler onClick)
    {
        var button = new Button
        {
            Text = text,
            AutoSize = true,
            Height = 32,
            Padding = new Padding(10, 0, 10, 0),
            FlatStyle = FlatStyle.Flat,
            BackColor = ColorButtonSecondary,
            ForeColor = ColorText,
            Cursor = Cursors.Hand,
            Margin = new Padding(0, 0, 8, 0)
        };
        button.FlatAppearance.BorderColor = ColorBorder;
        button.FlatAppearance.BorderSize = 1;
        button.FlatAppearance.MouseOverBackColor = ColorHoverSecondary;
        button.Click += onClick;
        return button;
    }
}
