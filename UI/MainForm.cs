using MatrixSolver.Core;

namespace MatrixSolver.UI;

// The one and only window. It has three "pages" (panels); only one is visible at a time:
//   1) Input page   - choose the operation, type the matrix / equations
//   2) Steps page   - walk through every row operation
//   3) Results page - classification, final matrix and answer, export to PDF
public sealed class MainForm : Form
{
    // ----- pages and navigation -----
    private readonly Panel inputPage = new();
    private readonly Panel stepsPage = new();
    private readonly Panel resultsPage = new();
    private readonly Button navInput = new();
    private readonly Button navSteps = new();
    private readonly Button navResults = new();

    // ----- input page controls -----
    private readonly RadioButton reduceRadio = new() { Text = "Reduce Matrix", AutoSize = true, Checked = true };
    private readonly RadioButton solveRadio = new() { Text = "Solve System", AutoSize = true };
    private readonly Panel reduceOptions = new();
    private readonly Panel solveOptions = new();
    private readonly ComboBox outputCombo = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 270 };
    private readonly ComboBox methodCombo = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 270 };
    private readonly ComboBox inputTypeCombo = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 230 };
    private readonly Panel gridToolbar = new();
    private readonly Label rowsLabel = new();
    private readonly Label columnsLabel = new();
    private readonly NumericUpDown rowCount = new() { Minimum = 1, Maximum = 20, Value = 3, Width = 64 };
    private readonly NumericUpDown columnCount = new() { Minimum = 1, Maximum = 20, Value = 4, Width = 64 };
    private readonly Label namesLabel = new();
    private Button applyButton = new();
    private readonly TextBox namesBox = new() { Width = 170, PlaceholderText = "e.g. x, y, z" };
    private readonly DataGridView inputGrid = new();
    private readonly TextBox equationBox = new();
    private readonly Label statusLabel = new();

    // ----- steps page controls -----
    private readonly Label stepTitle = new();
    private readonly Label stepExplanation = new();
    private readonly Label beforeCaption = new();
    private readonly Label afterCaption = new();
    private readonly MatrixCanvas beforeCanvas = new() { Dock = DockStyle.Fill };
    private readonly MatrixCanvas afterCanvas = new() { Dock = DockStyle.Fill };
    private readonly TableLayoutPanel canvasArea = new();
    private readonly TextBox allStepsBox = new();
    private readonly Button previousButton = new();
    private readonly Button nextButton = new();
    private readonly Button allStepsButton = new();
    private readonly Label stepCounter = new();

    // ----- results page controls -----
    private readonly Label banner = new();
    private readonly Label summaryLabel = new();
    private readonly MatrixCanvas finalCanvas = new() { Dock = DockStyle.Fill };
    private readonly Label finalMatrixCaption = new();
    private readonly TextBox answerBox = new();
    private readonly Button exportButton = new();

    // ----- data -----
    private SolveResult? result;          // the latest solution (null until the user presses Solve)
    private int currentStep;              // index of the step being shown
    private bool showingAllSteps;
    private bool loading;                 // true while we fill controls from code (ignore change events)
    private InputSnapshot originalInput = new();

    public MainForm()
    {
        Text = "Matrix Solver";
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(1000, 700);
        Size = new Size(1180, 800);
        BackColor = Theme.Background;
        Font = Theme.Body(10);

        BuildWindow();
        BuildInputPage();
        BuildStepsPage();
        BuildResultsPage();

        // Start with a 3 x 4 grid of zeros and an example system.
        equationBox.Text = "x + y + z = 6\r\n2y + 5z = -4\r\n2x + 5y - z = 27";
        ResizeGrid(3, 4);
        UpdateInputMode();
        originalInput = TakeSnapshot();
        ShowPage(inputPage);
    }

    // ------------------------------------------------------------------
    // Window frame: header with title and page buttons
    // ------------------------------------------------------------------
    private void BuildWindow()
    {
        // The page container fills the window under the header.
        var body = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Background };
        foreach (Panel page in new[] { inputPage, stepsPage, resultsPage })
        {
            page.Dock = DockStyle.Fill;
            page.Padding = new Padding(20);
            page.BackColor = Theme.Background;
            body.Controls.Add(page);
        }

        var header = new Panel { Dock = DockStyle.Top, Height = 84, BackColor = Theme.Forest };
        header.Controls.Add(MakeLabel("Matrix Solver", 20, true, Color.White, 24, 10));
        header.Controls.Add(MakeLabel("Matrix Reduction & Linear Systems", 10, false, Theme.Sage, 27, 50));

        // Page buttons on the right side of the header.
        var navPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Right, Width = 480, FlowDirection = FlowDirection.LeftToRight,
            Padding = new Padding(0, 24, 16, 0), BackColor = Theme.Forest
        };
        SetupNavButton(navInput, "1  Input", inputPage);
        SetupNavButton(navSteps, "2  Steps", stepsPage);
        SetupNavButton(navResults, "3  Results", resultsPage);
        navPanel.Controls.Add(navInput);
        navPanel.Controls.Add(navSteps);
        navPanel.Controls.Add(navResults);
        header.Controls.Add(navPanel);

        // Fill control first, Top control second (WinForms docking rule).
        Controls.Add(body);
        Controls.Add(header);
    }

    private void SetupNavButton(Button button, string text, Panel page)
    {
        button.Text = text;
        button.Size = new Size(140, 38);
        button.Margin = new Padding(0, 0, 8, 0);
        button.FlatStyle = FlatStyle.Flat;
        button.FlatAppearance.BorderSize = 0;
        button.Font = new Font("Segoe UI Semibold", 10);
        button.Cursor = Cursors.Hand;
        button.Click += (_, _) =>
        {
            // Steps and Results only make sense after a solution exists.
            if (page != inputPage && result == null)
            {
                MessageBox.Show("Please enter your data and press Solve first.", "Nothing to show yet",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            ShowPage(page);
        };
    }

    // Shows one page, hides the others and highlights the matching header button.
    private void ShowPage(Panel page)
    {
        inputPage.Visible = page == inputPage;
        stepsPage.Visible = page == stepsPage;
        resultsPage.Visible = page == resultsPage;
        page.BringToFront();

        MarkNavButton(navInput, page == inputPage);
        MarkNavButton(navSteps, page == stepsPage);
        MarkNavButton(navResults, page == resultsPage);
    }

    private static void MarkNavButton(Button button, bool active)
    {
        button.BackColor = active ? Theme.Terracotta : Color.FromArgb(0x24, 0x56, 0x4F);
        button.ForeColor = active ? Theme.Forest : Color.White;
    }

    // ------------------------------------------------------------------
    // PAGE 1: Input
    // ------------------------------------------------------------------
    private void BuildInputPage()
    {
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3 };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 128));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 64));
        inputPage.Controls.Add(layout);

        // ---- Card 1: operation and options ----
        var options = MakeCard();
        options.Controls.Add(MakeLabel("OPERATION", 8, true, Theme.Muted, 18, 12));
        reduceRadio.Location = new Point(18, 38);
        solveRadio.Location = new Point(18, 70);
        options.Controls.Add(reduceRadio);
        options.Controls.Add(solveRadio);

        // Options shown only in "Reduce Matrix" mode.
        reduceOptions.SetBounds(230, 8, 700, 100);
        reduceOptions.Controls.Add(MakeLabel("OUTPUT FORM", 8, true, Theme.Muted, 0, 4));
        outputCombo.Items.AddRange(new object[] { "REF - Row Echelon Form", "RREF - Reduced Row Echelon Form" });
        outputCombo.SelectedIndex = 1;
        outputCombo.Location = new Point(0, 26);
        reduceOptions.Controls.Add(outputCombo);
        reduceOptions.Controls.Add(MakeLabel("Rows = equations. Columns = variables + constants (the last column holds the constants).",
            9, false, Theme.Muted, 0, 62));
        options.Controls.Add(reduceOptions);

        // Options shown only in "Solve System" mode.
        solveOptions.SetBounds(230, 8, 700, 100);
        solveOptions.Controls.Add(MakeLabel("METHOD", 8, true, Theme.Muted, 0, 4));
        methodCombo.Items.AddRange(new object[] { "Gaussian Elimination (REF)", "Gauss-Jordan Elimination (RREF)" });
        methodCombo.SelectedIndex = 0;
        methodCombo.Location = new Point(0, 26);
        solveOptions.Controls.Add(methodCombo);
        solveOptions.Controls.Add(MakeLabel("INPUT TYPE", 8, true, Theme.Muted, 300, 4));
        inputTypeCombo.Items.AddRange(new object[] { "System of equations (text)", "Augmented matrix [A | b]" });
        inputTypeCombo.SelectedIndex = 0;
        inputTypeCombo.Location = new Point(300, 26);
        solveOptions.Controls.Add(inputTypeCombo);
        solveOptions.Controls.Add(MakeLabel("The solution type (unique / infinite / none) is detected automatically.",
            9, false, Theme.Muted, 0, 62));
        options.Controls.Add(solveOptions);
        layout.Controls.Add(options, 0, 0);

        reduceRadio.CheckedChanged += (_, _) => { if (!loading) UpdateInputMode(); };
        inputTypeCombo.SelectedIndexChanged += (_, _) => { if (!loading) UpdateInputMode(); };

        // ---- Card 2: where the user types ----
        var inputCard = MakeCard();
        inputCard.Padding = new Padding(16);

        ConfigureGrid();
        inputGrid.Dock = DockStyle.Fill;
        equationBox.Dock = DockStyle.Fill;
        equationBox.Multiline = true;
        equationBox.AcceptsReturn = true;
        equationBox.ScrollBars = ScrollBars.Vertical;
        equationBox.Font = Theme.Mono(13);
        equationBox.BackColor = Color.White;
        equationBox.ForeColor = Theme.Text;
        equationBox.BorderStyle = BorderStyle.FixedSingle;

        // Toolbar above the grid: rows, columns (or variables), variable names.
        gridToolbar.Dock = DockStyle.Top;
        gridToolbar.Height = 50;
        rowsLabel.Text = "ROWS";
        columnsLabel.Text = "COLUMNS";
        namesLabel.Text = "VARIABLE NAMES";
        foreach (Label label in new[] { rowsLabel, columnsLabel, namesLabel })
        {
            label.AutoSize = true;
            label.Font = new Font("Segoe UI", 8, FontStyle.Bold);
            label.ForeColor = Theme.Muted;
        }
        rowsLabel.Location = new Point(0, 8);
        rowCount.Location = new Point(56, 4);
        columnsLabel.Location = new Point(140, 8);
        columnCount.Location = new Point(224, 4);
        applyButton = MakeButton("Apply size", Theme.Sage, Theme.Forest, 110);
        applyButton.Height = 30;
        applyButton.Location = new Point(304, 2);
        applyButton.Click += (_, _) => ResizeGrid((int)rowCount.Value, GridColumnsFromSpinner());
        namesLabel.Location = new Point(440, 8);
        namesBox.Location = new Point(560, 4);
        namesBox.Leave += (_, _) => RefreshGridHeaders();
        gridToolbar.Controls.AddRange(new Control[] { rowsLabel, rowCount, columnsLabel, columnCount, applyButton, namesLabel, namesBox });

        // Fill controls first, toolbar last (docking order).
        inputCard.Controls.Add(inputGrid);
        inputCard.Controls.Add(equationBox);
        inputCard.Controls.Add(gridToolbar);
        layout.Controls.Add(inputCard, 0, 1);

        // ---- Button bar ----
        var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight, Padding = new Padding(0, 8, 0, 0) };
        var importButton = MakeButton("Import PDF", Theme.Beige, Theme.Forest, 120);
        var resetButton = MakeButton("Reset", Theme.Beige, Theme.Forest, 100);
        var clearButton = MakeButton("Clear All", Theme.Beige, Theme.Forest, 110);
        var solveButton = MakeButton("Solve  →", Theme.Forest, Color.White, 150);
        importButton.Click += ImportPdf;
        resetButton.Click += (_, _) => ResetInput();
        clearButton.Click += (_, _) => ClearAll();
        solveButton.Click += (_, _) => SolveClicked();
        statusLabel.AutoSize = true;
        statusLabel.Margin = new Padding(16, 12, 0, 0);
        statusLabel.ForeColor = Theme.Muted;
        statusLabel.Text = "Ready.";
        buttons.Controls.AddRange(new Control[] { importButton, resetButton, clearButton, solveButton, statusLabel });
        layout.Controls.Add(buttons, 0, 2);
    }

    private void ConfigureGrid()
    {
        inputGrid.BackgroundColor = Color.White;
        inputGrid.BorderStyle = BorderStyle.None;
        inputGrid.GridColor = Theme.Border;
        inputGrid.AllowUserToAddRows = false;
        inputGrid.AllowUserToDeleteRows = false;
        inputGrid.AllowUserToResizeRows = false;
        inputGrid.RowHeadersWidth = 56;
        inputGrid.MultiSelect = false;
        inputGrid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        inputGrid.ColumnHeadersHeight = 36;
        inputGrid.RowTemplate.Height = 38;
        inputGrid.EnableHeadersVisualStyles = false;
        inputGrid.ColumnHeadersDefaultCellStyle.BackColor = Theme.Forest;
        inputGrid.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
        inputGrid.ColumnHeadersDefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
        inputGrid.ColumnHeadersDefaultCellStyle.SelectionBackColor = Theme.Forest;
        inputGrid.RowHeadersDefaultCellStyle.BackColor = Theme.Cream;
        inputGrid.RowHeadersDefaultCellStyle.ForeColor = Theme.Muted;
        inputGrid.RowHeadersDefaultCellStyle.SelectionBackColor = Theme.Cream;
        inputGrid.DefaultCellStyle.Font = Theme.Mono(12);
        inputGrid.DefaultCellStyle.ForeColor = Theme.Text;
        inputGrid.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
        inputGrid.DefaultCellStyle.SelectionBackColor = Theme.Sage;
        inputGrid.DefaultCellStyle.SelectionForeColor = Theme.Forest;
    }

    // ------------------------------------------------------------------
    // Input page behaviour
    // ------------------------------------------------------------------

    private bool IsSolveMode => solveRadio.Checked;
    private bool UsesEquationText => IsSolveMode && inputTypeCombo.SelectedIndex == 0;

    // Whenever the numbers are typed in the grid, the LAST column holds the constants of the system.
    private bool LastColumnIsConstants => !UsesEquationText;

    // The grid has exactly as many columns as the number chosen in the "Columns" box.
    // (For a system: columns = variables + 1 constants column, rows = number of equations.)
    private int GridColumnsFromSpinner() => (int)columnCount.Value;

    // Called whenever the operation or the input type changes: shows the right controls.
    private void UpdateInputMode()
    {
        reduceOptions.Visible = !IsSolveMode;
        solveOptions.Visible = IsSolveMode;
        equationBox.Visible = UsesEquationText;
        inputGrid.Visible = !UsesEquationText;
        gridToolbar.Visible = !UsesEquationText;
        namesLabel.Visible = LastColumnIsConstants;
        namesBox.Visible = LastColumnIsConstants;
        columnsLabel.Text = LastColumnIsConstants ? "COLUMNS (variables + constants)" : "COLUMNS";
        // Move the controls that come after the label so nothing overlaps.
        int shift = LastColumnIsConstants ? 120 : 0;
        columnCount.Location = new Point(224 + shift, 4);
        applyButton.Location = new Point(304 + shift, 2);
        namesLabel.Location = new Point(440 + shift, 8);
        namesBox.Location = new Point(560 + shift, 4);
        RefreshGridHeaders();      // C1, C2, ... for a matrix; x, y, z, b for a system
    }

    // Changes the grid size but keeps the numbers that are still inside the new size.
    private void ResizeGrid(int rows, int columns)
    {
        var oldValues = new string[inputGrid.Rows.Count, inputGrid.Columns.Count];
        for (int r = 0; r < inputGrid.Rows.Count; r++)
            for (int c = 0; c < inputGrid.Columns.Count; c++)
                oldValues[r, c] = Convert.ToString(inputGrid.Rows[r].Cells[c].Value) ?? "0";

        inputGrid.Columns.Clear();
        inputGrid.Rows.Clear();
        for (int c = 0; c < columns; c++)
            inputGrid.Columns.Add(new DataGridViewTextBoxColumn { SortMode = DataGridViewColumnSortMode.NotSortable });
        inputGrid.Rows.Add(rows);

        for (int r = 0; r < rows; r++)
        {
            inputGrid.Rows[r].HeaderCell.Value = "R" + (r + 1);
            for (int c = 0; c < columns; c++)
            {
                bool existed = r < oldValues.GetLength(0) && c < oldValues.GetLength(1);
                inputGrid.Rows[r].Cells[c].Value = existed ? oldValues[r, c] : "0";
            }
        }

        RefreshGridHeaders();
    }

    // Column titles: C1, C2, ... for a plain matrix; x, y, z, b for an augmented matrix.
    private void RefreshGridHeaders()
    {
        int columns = inputGrid.Columns.Count;
        List<string> names = new();
        if (LastColumnIsConstants && columns >= 2)
        {
            if (!TryReadVariableNames(columns - 1, out names, out _))
                names = DefaultVariableNames(columns - 1);   // typed names are not valid yet: use defaults
        }

        for (int c = 0; c < columns; c++)
        {
            if (!LastColumnIsConstants) inputGrid.Columns[c].HeaderText = "C" + (c + 1);
            else inputGrid.Columns[c].HeaderText = c < columns - 1 ? names[c] : "b";
        }
    }

    // x, y, z for up to 3 variables, otherwise x1, x2, x3, ...
    private static List<string> DefaultVariableNames(int count)
    {
        if (count <= 3) return new List<string> { "x", "y", "z" }.GetRange(0, count);
        var names = new List<string>();
        for (int i = 1; i <= count; i++) names.Add("x" + i);
        return names;
    }

    // Reads the names typed by the user. Empty box = default names.
    private bool TryReadVariableNames(int expectedCount, out List<string> names, out string error)
    {
        error = "";
        string text = namesBox.Text.Trim();
        if (text.Length == 0)
        {
            names = DefaultVariableNames(expectedCount);
            return true;
        }

        names = text.Split(new[] { ',', ' ', ';' }, StringSplitOptions.RemoveEmptyEntries).ToList();
        if (names.Count != expectedCount)
        {
            error = $"You typed {names.Count} variable name(s) but the matrix has {expectedCount} variable column(s).";
            return false;
        }
        foreach (string name in names)
        {
            if (!MatrixParser.IsValidVariableName(name))
            {
                error = $"'{name}' is not a valid variable name. Use letters (and digits after a letter), e.g. x, y, a, x1.";
                return false;
            }
        }
        if (names.Select(n => n.ToLowerInvariant()).Distinct().Count() != names.Count)
        {
            error = "Each variable name must be different.";
            return false;
        }
        return true;
    }

    // Reads every cell of the grid. Shows exactly which cell is wrong if something is invalid.
    private Matrix ReadGrid()
    {
        inputGrid.EndEdit();     // make sure a cell that is still being edited is saved
        var rows = new List<double[]>();
        for (int r = 0; r < inputGrid.Rows.Count; r++)
        {
            var row = new double[inputGrid.Columns.Count];
            for (int c = 0; c < row.Length; c++)
            {
                string text = Convert.ToString(inputGrid.Rows[r].Cells[c].Value)?.Trim() ?? "";
                if (!MatrixParser.TryParseNumber(text, out row[c]))
                {
                    inputGrid.CurrentCell = inputGrid.Rows[r].Cells[c];    // jump to the wrong cell
                    string what = text.Length == 0 ? "is empty" : $"contains '{text}', which is not a number";
                    throw new FormatException($"Row {r + 1}, column {c + 1} {what}.\nEnter a number such as 3, -2.5 or 1/2.");
                }
            }
            rows.Add(row);
        }
        return Matrix.FromRows(rows);
    }

    // ------------------------------------------------------------------
    // Solve / Clear All / Reset / Import PDF
    // ------------------------------------------------------------------

    private void SolveClicked()
    {
        try
        {
            SolveResult newResult;

            if (!IsSolveMode)
            {
                // Reduce Matrix: every column is part of the matrix.
                Matrix matrix = ReadGrid();
                ReductionMode mode = outputCombo.SelectedIndex == 0 ? ReductionMode.Ref : ReductionMode.Rref;
                // The last column holds the constants. REF = Gaussian elimination, RREF = Gauss-Jordan.
                if (matrix.Cols < 2)
                    throw new FormatException("The matrix needs at least two columns: the variables and the constants.");
                if (!TryReadVariableNames(matrix.Cols - 1, out List<string> variableNames, out string namesError))
                    throw new FormatException(namesError);
                newResult = GaussianSolver.SolveSystem(matrix, variableNames, mode);
            }
            else
            {
                // Solve System: get an augmented matrix [A | b] and the variable names.
                ReductionMode mode = methodCombo.SelectedIndex == 0 ? ReductionMode.Ref : ReductionMode.Rref;
                Matrix augmented;
                List<string> names;

                if (UsesEquationText)
                {
                    augmented = MatrixParser.ParseEquations(equationBox.Text, out names);
                }
                else
                {
                    augmented = ReadGrid();
                    if (augmented.Cols < 2)
                        throw new FormatException("An augmented matrix needs at least two columns: one or more variable columns and the constants column.");
                    if (!TryReadVariableNames(augmented.Cols - 1, out names, out string nameError))
                        throw new FormatException(nameError);
                }
                newResult = GaussianSolver.SolveSystem(augmented, names, mode);
            }

            result = newResult;
            originalInput = TakeSnapshot();      // "Reset" will bring back this input
            FillResultsPage();
            ShowStep(0);
            ShowPage(stepsPage);
            statusLabel.ForeColor = Theme.Muted;
            statusLabel.Text = $"Solved. {result.TotalSteps} step(s).";
        }
        catch (Exception ex)
        {
            statusLabel.ForeColor = Color.FromArgb(0xA8, 0x4F, 0x2A);
            statusLabel.Text = "Please correct the input.";
            MessageBox.Show(ex.Message, "Please check your input", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    // Clear All: empties the current input (and forgets the last solution).
    private void ClearAll()
    {
        for (int r = 0; r < inputGrid.Rows.Count; r++)
            for (int c = 0; c < inputGrid.Columns.Count; c++)
                inputGrid.Rows[r].Cells[c].Value = "0";
        equationBox.Text = "";
        namesBox.Text = "";
        RefreshGridHeaders();

        result = null;
        beforeCanvas.ClearMatrix("");
        afterCanvas.ClearMatrix("");
        statusLabel.ForeColor = Theme.Muted;
        statusLabel.Text = "Input cleared.";
        ShowPage(inputPage);
    }

    // Reset: puts back the input that was there at the last Solve / PDF import (or the start values).
    private void ResetInput()
    {
        ApplySnapshot(originalInput);
        statusLabel.ForeColor = Theme.Muted;
        statusLabel.Text = "Original input restored.";
        ShowPage(inputPage);
    }

    // A copy of everything the user typed, used by Reset.
    private sealed class InputSnapshot
    {
        public bool SolveMode;
        public int OutputIndex = 1;
        public int MethodIndex;
        public int InputTypeIndex;
        public int Rows = 3;
        public int SpinnerColumns = 4;
        public string[,] Cells = new string[0, 0];
        public string Equations = "";
        public string Names = "";
    }

    private InputSnapshot TakeSnapshot()
    {
        var snapshot = new InputSnapshot
        {
            SolveMode = IsSolveMode,
            OutputIndex = outputCombo.SelectedIndex,
            MethodIndex = methodCombo.SelectedIndex,
            InputTypeIndex = inputTypeCombo.SelectedIndex,
            Rows = (int)rowCount.Value,
            SpinnerColumns = (int)columnCount.Value,
            Equations = equationBox.Text,
            Names = namesBox.Text,
            Cells = new string[inputGrid.Rows.Count, inputGrid.Columns.Count]
        };
        for (int r = 0; r < inputGrid.Rows.Count; r++)
            for (int c = 0; c < inputGrid.Columns.Count; c++)
                snapshot.Cells[r, c] = Convert.ToString(inputGrid.Rows[r].Cells[c].Value) ?? "0";
        return snapshot;
    }

    private void ApplySnapshot(InputSnapshot snapshot)
    {
        loading = true;                                  // ignore change events while we restore
        solveRadio.Checked = snapshot.SolveMode;
        reduceRadio.Checked = !snapshot.SolveMode;
        outputCombo.SelectedIndex = snapshot.OutputIndex;
        methodCombo.SelectedIndex = snapshot.MethodIndex;
        inputTypeCombo.SelectedIndex = snapshot.InputTypeIndex;
        rowCount.Value = snapshot.Rows;
        columnCount.Value = snapshot.SpinnerColumns;
        equationBox.Text = snapshot.Equations;
        namesBox.Text = snapshot.Names;
        loading = false;

        UpdateInputMode();
        ResizeGrid(snapshot.Cells.GetLength(0), snapshot.Cells.GetLength(1));
        for (int r = 0; r < snapshot.Cells.GetLength(0); r++)
            for (int c = 0; c < snapshot.Cells.GetLength(1); c++)
                inputGrid.Rows[r].Cells[c].Value = snapshot.Cells[r, c];
    }

    // Import PDF (kept from the original project): reads the selectable text of a PDF.
    private void ImportPdf(object? sender, EventArgs e)
    {
        using var dialog = new OpenFileDialog
        {
            Filter = "PDF documents (*.pdf)|*.pdf",
            Title = "Import matrix or equations from PDF"
        };
        if (dialog.ShowDialog() != DialogResult.OK) return;

        try
        {
            string extracted = PdfTextImporter.ExtractText(dialog.FileName);
            if (string.IsNullOrWhiteSpace(extracted))
                throw new InvalidOperationException("No selectable text was found. This may be a scanned PDF; image-based PDFs need OCR.");

            if (UsesEquationText)
            {
                equationBox.Text = NormalizePdfText(extracted);
            }
            else
            {
                // Keep only the lines that look like rows of numbers.
                var candidateLines = NormalizePdfText(extracted)
                    .Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
                    .Select(line => line.Trim())
                    .Where(line => line.Length > 0 && line.All(ch =>
                        char.IsDigit(ch) || char.IsWhiteSpace(ch) || "+-.,eE/".Contains(ch)))
                    .ToList();

                if (candidateLines.Count == 0)
                    throw new InvalidOperationException("No clear numeric matrix rows were detected. Switch to 'System of equations (text)' to review the extracted text.");

                Matrix parsed = MatrixParser.ParseMatrixText(string.Join(Environment.NewLine, candidateLines));
                int spinnerColumns = parsed.Cols;
                if (LastColumnIsConstants && spinnerColumns < 2)
                    throw new InvalidOperationException("A system needs at least two columns: the variables and the constants.");
                if (parsed.Rows > rowCount.Maximum || spinnerColumns > columnCount.Maximum)
                    throw new InvalidOperationException("The detected matrix is larger than the supported input grid (maximum 20 x 20).");

                rowCount.Value = parsed.Rows;
                columnCount.Value = spinnerColumns;
                ResizeGrid(parsed.Rows, parsed.Cols);
                for (int r = 0; r < parsed.Rows; r++)
                    for (int c = 0; c < parsed.Cols; c++)
                        inputGrid.Rows[r].Cells[c].Value = GaussianSolver.Fmt(parsed.Values[r, c]);
            }
            originalInput = TakeSnapshot();
            statusLabel.ForeColor = Theme.Muted;
            statusLabel.Text = "PDF imported. Please review the values before solving.";
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message + "\n\nPlease review imported content before solving. Scanned PDFs are not supported.",
                "PDF import", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }

    private static string NormalizePdfText(string text) =>
        text.Replace('−', '-').Replace('×', '*').Replace('·', '*');

    // ------------------------------------------------------------------
    // PAGE 2: Step-by-step solution
    // ------------------------------------------------------------------
    private void BuildStepsPage()
    {
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3 };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 128));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 64));
        stepsPage.Controls.Add(layout);

        // ---- Top card: operation + explanation ----
        var infoCard = MakeCard();
        infoCard.Padding = new Padding(18, 12, 18, 8);
        stepTitle.Dock = DockStyle.Top;
        stepTitle.Height = 36;
        stepTitle.Font = Theme.Heading(15);
        stepTitle.ForeColor = Theme.Forest;
        stepExplanation.Dock = DockStyle.Fill;
        stepExplanation.Font = Theme.Body(11);
        stepExplanation.ForeColor = Theme.Text;
        infoCard.Controls.Add(stepExplanation);   // Fill first
        infoCard.Controls.Add(stepTitle);         // Top last
        layout.Controls.Add(infoCard, 0, 0);

        // ---- Middle: "before" and "after" matrices side by side, or the list of all steps ----
        var middle = new Panel { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 0, 11) };

        canvasArea.Dock = DockStyle.Fill;
        canvasArea.ColumnCount = 2;
        canvasArea.RowCount = 2;
        canvasArea.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        canvasArea.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        canvasArea.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
        canvasArea.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        foreach (Label caption in new[] { beforeCaption, afterCaption })
        {
            caption.Dock = DockStyle.Fill;
            caption.Font = new Font("Segoe UI", 8, FontStyle.Bold);
            caption.ForeColor = Theme.Muted;
            caption.BackColor = Theme.Surface;
            caption.TextAlign = ContentAlignment.MiddleLeft;
            caption.Padding = new Padding(14, 0, 0, 0);
            caption.Margin = new Padding(0);
        }
        beforeCaption.Text = "BEFORE THIS STEP";
        afterCaption.Text = "AFTER THIS STEP";
        beforeCanvas.Margin = new Padding(0, 0, 6, 0);
        afterCanvas.Margin = new Padding(6, 0, 0, 0);
        beforeCaption.Margin = new Padding(0, 0, 6, 0);
        afterCaption.Margin = new Padding(6, 0, 0, 0);
        canvasArea.Controls.Add(beforeCaption, 0, 0);
        canvasArea.Controls.Add(afterCaption, 1, 0);
        canvasArea.Controls.Add(beforeCanvas, 0, 1);
        canvasArea.Controls.Add(afterCanvas, 1, 1);

        allStepsBox.Dock = DockStyle.Fill;
        allStepsBox.Multiline = true;
        allStepsBox.ReadOnly = true;
        allStepsBox.ScrollBars = ScrollBars.Vertical;
        allStepsBox.Font = Theme.Mono(11);
        allStepsBox.BackColor = Theme.Surface;
        allStepsBox.ForeColor = Theme.Text;
        allStepsBox.BorderStyle = BorderStyle.None;
        allStepsBox.Visible = false;

        middle.Controls.Add(canvasArea);
        middle.Controls.Add(allStepsBox);
        layout.Controls.Add(middle, 0, 1);

        // ---- Bottom: navigation buttons ----
        var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight, Padding = new Padding(0, 8, 0, 0) };
        previousButton.Text = "← Previous Step";
        StyleButton(previousButton, Theme.Beige, Theme.Forest, 160);
        nextButton.Text = "Next Step →";
        StyleButton(nextButton, Theme.Forest, Color.White, 160);
        allStepsButton.Text = "Show All Steps";
        StyleButton(allStepsButton, Theme.Sage, Theme.Forest, 160);
        previousButton.Click += (_, _) => ShowStep(currentStep - 1);
        nextButton.Click += (_, _) => NextStepClicked();
        allStepsButton.Click += (_, _) => ToggleAllSteps();
        stepCounter.AutoSize = true;
        stepCounter.Margin = new Padding(16, 12, 0, 0);
        stepCounter.ForeColor = Theme.Muted;
        buttons.Controls.AddRange(new Control[] { previousButton, nextButton, allStepsButton, stepCounter });
        layout.Controls.Add(buttons, 0, 2);
    }

    // Displays one step: the matrix before it, the matrix after it, and the explanation.
    private void ShowStep(int index)
    {
        if (result == null) return;
        currentStep = Math.Clamp(index, 0, result.Steps.Count - 1);
        SolverStep step = result.Steps[currentStep];
        bool hasConstants = result.IsSystem;

        afterCanvas.Display(step.Values, hasConstants, step.PivotRow, step.PivotColumn, step.TargetRow, HeadersOf(result));

        if (currentStep > 0)
        {
            SolverStep previous = result.Steps[currentStep - 1];
            beforeCanvas.Display(previous.Values, hasConstants, step.PivotRow, step.PivotColumn, step.TargetRow, HeadersOf(result));
        }
        else
        {
            beforeCanvas.ClearMatrix("This is the first step, so there is no earlier matrix.");
        }

        stepTitle.Text = step.Operation;
        stepExplanation.Text = step.Explanation;
        stepCounter.Text = $"Step {currentStep + 1} of {result.Steps.Count}";

        bool last = currentStep == result.Steps.Count - 1;
        previousButton.Enabled = currentStep > 0 && !showingAllSteps;
        nextButton.Enabled = !showingAllSteps;
        nextButton.Text = last ? "Final Results →" : "Next Step →";
    }

    // Column titles for a system: the variable names followed by "Constants". A plain matrix has no titles.
    private static string[]? HeadersOf(SolveResult solved)
    {
        if (!solved.IsSystem) return null;
        var headers = new List<string>(solved.VariableNames);
        headers.Add("Constants");
        return headers.ToArray();
    }

    private void NextStepClicked()
    {
        if (result == null) return;
        if (currentStep >= result.Steps.Count - 1) ShowPage(resultsPage);   // after the last step: show results
        else ShowStep(currentStep + 1);
    }

    // "Show All Steps" switches between the one-step view and a scrollable list of every step.
    private void ToggleAllSteps()
    {
        if (result == null) return;
        showingAllSteps = !showingAllSteps;
        if (showingAllSteps) allStepsBox.Text = ReportBuilder.BuildStepsText(result);
        canvasArea.Visible = !showingAllSteps;
        allStepsBox.Visible = showingAllSteps;
        allStepsButton.Text = showingAllSteps ? "Back to Step View" : "Show All Steps";
        ShowStep(currentStep);      // refreshes the button states
    }

    // ------------------------------------------------------------------
    // PAGE 3: Final results
    // ------------------------------------------------------------------
    private void BuildResultsPage()
    {
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4 };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 74));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 50));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 64));
        resultsPage.Controls.Add(layout);

        banner.Dock = DockStyle.Fill;
        banner.Font = Theme.Heading(20);
        banner.ForeColor = Theme.Forest;
        banner.TextAlign = ContentAlignment.MiddleLeft;
        banner.Padding = new Padding(20, 0, 0, 0);
        banner.Margin = new Padding(0, 0, 0, 10);
        layout.Controls.Add(banner, 0, 0);

        summaryLabel.Dock = DockStyle.Fill;
        summaryLabel.Font = Theme.Body(10.5f);
        summaryLabel.ForeColor = Theme.Text;
        summaryLabel.TextAlign = ContentAlignment.MiddleLeft;
        layout.Controls.Add(summaryLabel, 0, 1);

        // Two cards side by side: final matrix (left) and answer (right).
        var content = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Margin = new Padding(0, 0, 0, 10) };
        content.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        content.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));

        var matrixCard = MakeCard();
        matrixCard.Margin = new Padding(0, 0, 8, 0);
        matrixCard.Padding = new Padding(12);
        finalMatrixCaption.Dock = DockStyle.Top;
        finalMatrixCaption.Height = 28;
        finalMatrixCaption.Font = new Font("Segoe UI", 8, FontStyle.Bold);
        finalMatrixCaption.ForeColor = Theme.Muted;
        matrixCard.Controls.Add(finalCanvas);
        matrixCard.Controls.Add(finalMatrixCaption);

        var answerCard = MakeCard();
        answerCard.Margin = new Padding(8, 0, 0, 0);
        answerCard.Padding = new Padding(12);
        var answerCaption = new Label
        {
            Text = "SOLUTION", Dock = DockStyle.Top, Height = 28,
            Font = new Font("Segoe UI", 8, FontStyle.Bold), ForeColor = Theme.Muted
        };
        answerBox.Dock = DockStyle.Fill;
        answerBox.Multiline = true;
        answerBox.ReadOnly = true;
        answerBox.ScrollBars = ScrollBars.Vertical;
        answerBox.Font = Theme.Mono(15);
        answerBox.BackColor = Theme.Surface;
        answerBox.ForeColor = Theme.Text;
        answerBox.BorderStyle = BorderStyle.None;
        answerCard.Controls.Add(answerBox);
        answerCard.Controls.Add(answerCaption);

        content.Controls.Add(matrixCard, 0, 0);
        content.Controls.Add(answerCard, 1, 0);
        layout.Controls.Add(content, 0, 2);

        // Buttons
        var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight, Padding = new Padding(0, 8, 0, 0) };
        exportButton.Text = "Export Solution to PDF";
        StyleButton(exportButton, Theme.Forest, Color.White, 220);
        var backButton = MakeButton("← Back to Steps", Theme.Beige, Theme.Forest, 160);
        var newButton = MakeButton("New Problem", Theme.Sage, Theme.Forest, 150);
        exportButton.Click += (_, _) => ExportPdf();
        backButton.Click += (_, _) => ShowPage(stepsPage);
        newButton.Click += (_, _) => ShowPage(inputPage);
        buttons.Controls.AddRange(new Control[] { exportButton, backButton, newButton });
        layout.Controls.Add(buttons, 0, 3);
    }

    // Fills the results page from the latest solution.
    private void FillResultsPage()
    {
        if (result == null) return;

        // Banner: the classification (or the reduction type for a plain matrix).
        if (result.IsSystem)
        {
            banner.Text = ReportBuilder.ClassificationName(result.Type);
            banner.BackColor = result.Type == SolutionType.Unique ? Theme.UniqueColor
                             : result.Type == SolutionType.Infinite ? Theme.InfiniteColor
                             : Theme.NoSolutionColor;
        }
        else
        {
            banner.Text = result.Mode == ReductionMode.Ref ? "Row Echelon Form (REF)" : "Reduced Row Echelon Form (RREF)";
            banner.BackColor = Theme.Sage;
        }

        summaryLabel.Text = $"Operation:  {result.Title}          Total steps:  {result.TotalSteps}";

        finalMatrixCaption.Text = result.Mode == ReductionMode.Ref ? "FINAL MATRIX (REF)" : "FINAL MATRIX (RREF)";
        finalCanvas.Display(result.FinalMatrix, result.IsSystem, null, null, null, HeadersOf(result));
        answerBox.Text = ReportBuilder.BuildAnswerText(result);

        showingAllSteps = false;
        canvasArea.Visible = true;
        allStepsBox.Visible = false;
        allStepsButton.Text = "Show All Steps";
    }

    private void ExportPdf()
    {
        if (result == null) return;
        using var dialog = new SaveFileDialog
        {
            Filter = "PDF document (*.pdf)|*.pdf",
            FileName = "MatrixSolver_Solution.pdf",
            Title = "Export solution to PDF"
        };
        if (dialog.ShowDialog() != DialogResult.OK) return;

        try
        {
            PdfExporter.Save(dialog.FileName, ReportBuilder.BuildFullReport(result));
            MessageBox.Show("The solution was saved to:\n" + dialog.FileName, "Export finished",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show("The PDF could not be saved.\n" + ex.Message, "Export failed",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    // ------------------------------------------------------------------
    // Small helpers that create styled controls
    // ------------------------------------------------------------------
    private static Panel MakeCard() => new Panel
    {
        Dock = DockStyle.Fill,
        BackColor = Theme.Surface,
        Margin = new Padding(0, 0, 0, 11),
        Padding = new Padding(14)
    };

    private static Label MakeLabel(string text, float size, bool bold, Color color, int x, int y) => new Label
    {
        Text = text,
        AutoSize = true,
        Font = new Font("Segoe UI", size, bold ? FontStyle.Bold : FontStyle.Regular),
        ForeColor = color,
        Location = new Point(x, y)
    };

    private static Button MakeButton(string text, Color back, Color fore, int width)
    {
        var button = new Button { Text = text };
        StyleButton(button, back, fore, width);
        return button;
    }

    private static void StyleButton(Button button, Color back, Color fore, int width)
    {
        button.Size = new Size(width, 42);
        button.Margin = new Padding(0, 0, 10, 0);
        button.FlatStyle = FlatStyle.Flat;
        button.FlatAppearance.BorderSize = 0;
        button.BackColor = back;
        button.ForeColor = fore;
        button.Font = new Font("Segoe UI Semibold", 10);
        button.Cursor = Cursors.Hand;
    }
}
