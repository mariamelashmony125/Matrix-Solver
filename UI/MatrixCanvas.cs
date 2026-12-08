    using MatrixSolver.Core;
using System.Drawing.Drawing2D;

namespace MatrixSolver.UI;

// A control that draws one matrix with brackets, row labels and highlights.
// Highlights: pivot row (sage), pivot column (light sage), pivot element (terracotta),
// and the row being changed (beige, with an arrow on the right).
public sealed class MatrixCanvas : Control
{
    private double[,]? values;
    private bool hasConstantsColumn;
    private int? pivotRow, pivotColumn, targetRow;
    private string[]? columnHeaders;         // e.g. x, y, z, Constants (null = no headers)
    private string placeholder = "Your matrix will appear here";

    public MatrixCanvas()
    {
        DoubleBuffered = true;
        BackColor = Theme.Surface;
        ForeColor = Theme.Text;
        MinimumSize = new Size(200, 120);
    }

    // Shows a matrix. Pass null for the highlight values to draw a plain matrix.
    public void Display(double[,] matrix, bool constantsColumn, int? pivotRow, int? pivotColumn, int? targetRow,
        string[]? headers = null)
    {
        columnHeaders = headers;
        values = (double[,])matrix.Clone();
        hasConstantsColumn = constantsColumn;
        this.pivotRow = pivotRow;
        this.pivotColumn = pivotColumn;
        this.targetRow = targetRow;
        Invalidate();
    }

    public void ClearMatrix(string message)
    {
        values = null;
        placeholder = message;
        Invalidate();
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        if (values == null)
        {
            using var hintBrush = new SolidBrush(Theme.Muted);
            g.DrawString(placeholder, Theme.Body(10), hintBrush, 16, 16);
            return;
        }

        int rows = values.GetLength(0);
        int cols = values.GetLength(1);

        // Size of one cell: shrink when there are many columns or rows.
        float leftSpace = 48, rightSpace = 56, topSpace = 52;
        float cellWidth = Math.Clamp((Width - leftSpace - rightSpace) / cols, 36, 96);
        float cellHeight = Math.Clamp((Height - topSpace - 12) / rows, 26, 46);
        float fontSize = Math.Clamp(Math.Min(cellWidth / 5.2f, cellHeight / 2.6f), 8, 15);

        float matrixWidth = cols * cellWidth;
        float matrixHeight = rows * cellHeight;
        float startX = Math.Max(leftSpace, (Width - matrixWidth) / 2);
        float startY = Math.Max(topSpace, (Height - matrixHeight) / 2 + 8);

        using var gridPen = new Pen(Theme.Border, 1);
        using var bracketPen = new Pen(Theme.Forest, 2.5f);
        using var rowBrush = new SolidBrush(Theme.RowHighlight);
        using var columnBrush = new SolidBrush(Theme.ColumnHighlight);
        using var pivotBrush = new SolidBrush(Theme.PivotHighlight);
        using var targetBrush = new SolidBrush(Theme.TargetHighlight);
        using var textBrush = new SolidBrush(Theme.Text);
        using var mutedBrush = new SolidBrush(Theme.Muted);
        using var numberFont = new Font("Consolas", fontSize, FontStyle.Bold);
        using var labelFont = new Font("Segoe UI", 8, FontStyle.Bold);
        using var center = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };

        // 1) Backgrounds: pivot column, then target row, then pivot row, then the pivot element.
        for (int r = 0; r < rows; r++)
        {
            for (int c = 0; c < cols; c++)
            {
                float x = startX + c * cellWidth;
                float y = startY + r * cellHeight;
                if (pivotColumn == c) g.FillRectangle(columnBrush, x, y, cellWidth, cellHeight);
                if (targetRow == r) g.FillRectangle(targetBrush, x, y, cellWidth, cellHeight);
                if (pivotRow == r) g.FillRectangle(rowBrush, x, y, cellWidth, cellHeight);
                if (pivotRow == r && pivotColumn == c) g.FillRectangle(pivotBrush, x, y, cellWidth, cellHeight);
            }
        }

        // 2) Grid lines, numbers and row labels.
        for (int r = 0; r < rows; r++)
        {
            for (int c = 0; c < cols; c++)
            {
                float x = startX + c * cellWidth;
                float y = startY + r * cellHeight;
                g.DrawRectangle(gridPen, x, y, cellWidth, cellHeight);
                g.DrawString(GaussianSolver.Fmt(values[r, c]), numberFont, textBrush,
                    new RectangleF(x, y, cellWidth, cellHeight), center);
            }
            g.DrawString("R" + (r + 1), labelFont, mutedBrush,
                new RectangleF(startX - 42, startY + r * cellHeight, 34, cellHeight), center);
        }

        // 3) Vertical bar before the constants column (system mode only).
        if (hasConstantsColumn && cols > 1)
        {
            float barX = startX + (cols - 1) * cellWidth;
            using var barPen = new Pen(Theme.Forest, 2);
            g.DrawLine(barPen, barX, startY, barX, startY + matrixHeight);
        }

        // 4) Square brackets on both sides.
        float bracketDepth = 8;
        g.DrawLines(bracketPen, new[]
        {
            new PointF(startX + bracketDepth, startY - 4), new PointF(startX - 4, startY - 4),
            new PointF(startX - 4, startY + matrixHeight + 4), new PointF(startX + bracketDepth, startY + matrixHeight + 4)
        });
        float endX = startX + matrixWidth;
        g.DrawLines(bracketPen, new[]
        {
            new PointF(endX - bracketDepth, startY - 4), new PointF(endX + 4, startY - 4),
            new PointF(endX + 4, startY + matrixHeight + 4), new PointF(endX - bracketDepth, startY + matrixHeight + 4)
        });

        // 4b) Column titles (x, y, z, Constants) just above the matrix.
        if (columnHeaders != null)
        {
            using var headerBrush = new SolidBrush(Theme.Forest);
            for (int c = 0; c < cols && c < columnHeaders.Length; c++)
            {
                string title = columnHeaders[c];
                if (title == "Constants" && cellWidth < 64) title = "Const.";
                g.DrawString(title, labelFont, headerBrush,
                    new RectangleF(startX + c * cellWidth, startY - 26, cellWidth, 18), center);
            }
        }

        // 5) Label above the pivot column.
        if (pivotColumn.HasValue && pivotColumn.Value >= 0 && pivotColumn.Value < cols)
        {
            using var labelBrush = new SolidBrush(Theme.Forest);
            float labelX = startX + pivotColumn.Value * cellWidth;
            g.DrawString("pivot col", labelFont, labelBrush,
                new RectangleF(labelX - 10, startY - 46, cellWidth + 20, 16), center);
        }

        // 6) Arrow pointing at the row that changes.
        if (targetRow.HasValue && targetRow.Value >= 0 && targetRow.Value < rows)
        {
            float y = startY + targetRow.Value * cellHeight + cellHeight / 2;
            using var arrowPen = new Pen(Theme.Terracotta, 2.5f) { EndCap = LineCap.ArrowAnchor };
            g.DrawLine(arrowPen, endX + 34, y, endX + 12, y);
        }
    }
}
