using System.Globalization;

namespace MatrixSolver.Core;

// Does all the mathematics:
//   SolveSystem -> takes the augmented matrix (last column = constants), reduces it to REF (Gaussian)
//                  or RREF (Gauss-Jordan), then classifies the system and finds the solution.
// Every row operation is saved as a SolverStep so the screen can show it.
public static class GaussianSolver
{
    // Numbers smaller than this are treated as zero (protects against floating-point noise).
    public const double Epsilon = 1e-9;

    // ------------------------------------------------------------------
    // Solve a system (input = augmented matrix [A | b], the last column = constants)
    // ------------------------------------------------------------------
    public static SolveResult SolveSystem(Matrix augmented, List<string> names, ReductionMode mode)
    {
        double[,] a = (double[,])augmented.Values.Clone();
        int rows = a.GetLength(0);
        int variableCount = a.GetLength(1) - 1;          // last column = constants
        if (variableCount < 1)
            throw new ArgumentException("A system needs at least one variable column plus a constants column.");
        if (names.Count != variableCount)
            throw new ArgumentException("The number of variable names must match the number of variables.");

        var result = new SolveResult
        {
            IsSystem = true,
            Mode = mode,
            VariableNames = names,
            Title = mode == ReductionMode.Ref
                ? "Solve System - Gaussian Elimination"
                : "Solve System - Gauss-Jordan Elimination"
        };

        result.Steps.Add(Snapshot(a, "Augmented matrix", null, null, null,
            "This is the augmented matrix [A | b]. The last column holds the constants of the equations."));

        // Only the variable columns can contain pivots; the constants column never does.
        bool reduced = mode == ReductionMode.Rref;
        // Both methods turn every pivot into a Leading One (1).
        // Gaussian clears only BELOW each pivot; Gauss-Jordan clears ABOVE and BELOW.
        List<int> pivotColumns = Eliminate(a, variableCount, true, reduced, result.Steps);

        // Step A: look for a contradiction row such as  0 0 0 | 5.
        for (int r = 0; r < rows; r++)
        {
            if (RowCoefficientsAreZero(a, r, variableCount) && !IsZero(a[r, variableCount]))
            {
                result.Type = SolutionType.NoSolution;
                result.Message = $"Row {r + 1} says 0 = {Fmt(a[r, variableCount])}, which is impossible, so the equations contradict each other.";
                result.SolutionLines.Add("No solution exists.");
                result.ReasonLines.Add($"Row {r + 1} of the final matrix reads  {EquationText(a, r, names)}.");
                result.ReasonLines.Add($"All the variables have coefficient 0 in this row, but the constant is {Fmt(a[r, variableCount])} (not 0).");
                result.ReasonLines.Add($"That means 0 = {Fmt(a[r, variableCount])}, which is impossible, so no values of the variables can satisfy all the equations.");
                result.Steps.Add(Snapshot(a, "Contradiction found", r, null, null, result.Message));
                result.FinalMatrix = a;
                return result;
            }
        }

        // Step B: variables without a pivot are free variables (parameters).
        var freeColumns = new List<int>();
        for (int c = 0; c < variableCount; c++)
            if (!pivotColumns.Contains(c)) freeColumns.Add(c);

        result.Type = freeColumns.Count == 0 ? SolutionType.Unique : SolutionType.Infinite;

        // Explain WHY (this text is shown on the Final Results page).
        if (result.Type == SolutionType.Unique)
        {
            result.ReasonLines.Add("There is no contradiction (no row of the form 0 = a non-zero number).");
            result.ReasonLines.Add($"Every variable column has a pivot (a leading 1): {pivotColumns.Count} pivots for {variableCount} variables.");
            result.ReasonLines.Add("So each variable has exactly one value.");
        }
        else
        {
            for (int r = 0; r < rows; r++)
            {
                // A row with all coefficients 0 (its constant is 0 too, because contradictions were handled above).
                if (RowCoefficientsAreZero(a, r, variableCount))
                    result.ReasonLines.Add($"Row {r + 1}: all the coefficients are 0 and the constant is 0 (0 = 0). This equation gives no new information.");
            }
            if (rows < variableCount)
                result.ReasonLines.Add($"There are fewer equations ({rows}) than variables ({variableCount}).");
            result.ReasonLines.Add($"There is no contradiction, but there are only {pivotColumns.Count} pivots for {variableCount} variables.");
            string freeNames = string.Join(", ", freeColumns.Select(c => names[c]));
            result.ReasonLines.Add($"The variable(s) {freeNames} have no pivot, so they are free: they can take any value.");
        }

        // expressions[v] = value of variable v written as  constant + p1*t1 + p2*t2 ...
        // index 0 = constant, index k = coefficient of parameter t_k.
        double[][] expressions = new double[variableCount][];
        for (int v = 0; v < variableCount; v++) expressions[v] = new double[freeColumns.Count + 1];
        for (int k = 0; k < freeColumns.Count; k++) expressions[freeColumns[k]][k + 1] = 1;

        string[] parameterNames = MakeParameterNames(freeColumns.Count);

        // Step C: solve the pivot variables, starting from the LAST pivot row (back substitution).
        for (int row = pivotColumns.Count - 1; row >= 0; row--)
        {
            int pivotCol = pivotColumns[row];
            double[] e = new double[freeColumns.Count + 1];
            e[0] = a[row, variableCount];                       // start with the constant b

            for (int c = pivotCol + 1; c < variableCount; c++)  // move the other terms to the right side
            {
                if (IsZero(a[row, c])) continue;
                for (int k = 0; k < e.Length; k++)
                    e[k] -= a[row, c] * expressions[c][k];
            }
            for (int k = 0; k < e.Length; k++)                  // divide by the pivot coefficient
            {
                e[k] /= a[row, pivotCol];
                if (Math.Abs(e[k]) < Epsilon) e[k] = 0;
            }
            expressions[pivotCol] = e;

            // Gaussian elimination shows each back-substitution step; Gauss-Jordan reads the answer directly.
            if (!reduced)
            {
                string name = names[pivotCol];
                result.Steps.Add(Snapshot(a, $"Back substitution: find {name}", row, pivotCol, null,
                    $"Row {row + 1} reads  {EquationText(a, row, names)}.  Solve it for {name}, using the values already found below it:  {name} = {ExpressionText(e, parameterNames)}."));
            }
        }

        // Step D: build the final answer lines in the user's variable order.
        for (int v = 0; v < variableCount; v++)
        {
            if (freeColumns.Contains(v))
            {
                int k = freeColumns.IndexOf(v);
                result.SolutionLines.Add($"{names[v]} = {parameterNames[k]}   (free variable)");
            }
            else
            {
                result.SolutionLines.Add($"{names[v]} = {ExpressionText(expressions[v], parameterNames)}");
            }
        }

        if (result.Type == SolutionType.Unique)
        {
            result.Message = "Every variable has exactly one value.";
        }
        else
        {
            var freeNames = freeColumns.Select(c => names[c]).ToList();
            result.Message = $"There are infinitely many solutions. Free variable(s): {string.Join(", ", freeNames)}. "
                + "Each parameter t can be any real number.";
        }

        string lastTitle = reduced ? "Reading the solution from the RREF" : "REF completed";
        string lastText = reduced
            ? "The matrix is in reduced row echelon form, so each pivot variable can be read directly from its row."
            : "Row echelon form reached: every pivot is a Leading One (1), each pivot is to the right of the pivot above it, and all entries below the pivots are 0. The answer was found with the back substitution steps above.";
        result.Steps.Add(Snapshot(a, lastTitle, null, null, null, lastText));
        result.FinalMatrix = a;
        return result;
    }

    // ------------------------------------------------------------------
    // The elimination engine (used by both modes)
    //   usedColumns : how many columns (from the left) may contain pivots
    //   makeLeadingOne : true = divide the pivot row so the pivot becomes 1
    //   clearAbove     : false = clear below the pivot only (REF), true = clear above and below (RREF)
    // Returns the pivot column of each pivot row (pivotColumns[0] belongs to row 0, ...).
    // ------------------------------------------------------------------
    private static List<int> Eliminate(double[,] a, int usedColumns, bool makeLeadingOne, bool clearAbove, List<SolverStep> steps)
    {
        int rows = a.GetLength(0);
        int cols = a.GetLength(1);
        var pivotColumns = new List<int>();
        int pivotRow = 0;                                // the row that will receive the next pivot

        for (int col = 0; col < usedColumns && pivotRow < rows; col++)
        {
            // Look for the first non-zero entry in this column, from pivotRow downwards.
            int found = -1;
            for (int r = pivotRow; r < rows; r++)
            {
                if (!IsZero(a[r, col])) { found = r; break; }
            }

            if (found == -1)
            {
                steps.Add(Snapshot(a, $"Column {col + 1} has no pivot", null, col, null,
                    $"Every entry in column {col + 1} from row {pivotRow + 1} downwards is 0, so there is no pivot here. Move on to the next column."));
                continue;
            }

            // Swap rows if the pivot position holds a zero.
            if (found != pivotRow)
            {
                SwapRows(a, found, pivotRow);
                steps.Add(Snapshot(a, $"R{pivotRow + 1} ↔ R{found + 1}", pivotRow, col, found,
                    $"The entry in row {pivotRow + 1}, column {col + 1} was 0. Swap rows {pivotRow + 1} and {found + 1} so that a non-zero pivot sits in row {pivotRow + 1}."));
            }

            pivotColumns.Add(col);

            // Make the pivot a Leading One: divide the pivot row by the pivot.
            if (makeLeadingOne && Math.Abs(a[pivotRow, col] - 1) > Epsilon)
            {
                double pivotValue = a[pivotRow, col];
                for (int c = 0; c < cols; c++)
                {
                    a[pivotRow, c] /= pivotValue;
                    Clean(a, pivotRow, c);
                }
                a[pivotRow, col] = 1;
                steps.Add(Snapshot(a, $"R{pivotRow + 1} → R{pivotRow + 1} ÷ {Fmt(pivotValue)}", pivotRow, col, pivotRow,
                    $"The pivot in row {pivotRow + 1}, column {col + 1} is {Fmt(pivotValue)}. Divide the whole row by {Fmt(pivotValue)} to make the pivot equal to 1."));
            }

            // Clear the entries BELOW the pivot.
            for (int r = pivotRow + 1; r < rows; r++)
                ClearEntry(a, r, pivotRow, col, steps, "below");

            // Gauss-Jordan / RREF only: clear the entries ABOVE the pivot.
            if (clearAbove)
            {
                for (int r = 0; r < pivotRow; r++)
                    ClearEntry(a, r, pivotRow, col, steps, "above");
            }

            pivotRow++;
        }
        return pivotColumns;
    }

    // Row operation:  R_target = R_target - factor * R_pivot   (makes a[target, col] zero).
    private static void ClearEntry(double[,] a, int target, int pivotRow, int col, List<SolverStep> steps, string place)
    {
        if (IsZero(a[target, col])) return;              // already zero, nothing to do

        int cols = a.GetLength(1);
        double pivot = a[pivotRow, col];
        double entry = a[target, col];
        double factor = entry / pivot;

        for (int c = 0; c < cols; c++)
        {
            a[target, c] -= factor * a[pivotRow, c];
            Clean(a, target, c);
        }
        a[target, col] = 0;                              // exactly zero (avoids tiny leftovers)

        string operation;
        string multiplier = Math.Abs(Math.Abs(factor) - 1) < Epsilon ? "" : Fmt(Math.Abs(factor)) + "·";
        if (factor > 0)
            operation = $"R{target + 1} → R{target + 1} − {multiplier}R{pivotRow + 1}";
        else
            operation = $"R{target + 1} → R{target + 1} + {multiplier}R{pivotRow + 1}";

        string how = factor > 0
            ? $"subtract {Fmt(factor)} times row {pivotRow + 1} from row {target + 1}"
            : $"add {Fmt(-factor)} times row {pivotRow + 1} to row {target + 1}";

        steps.Add(Snapshot(a, operation, pivotRow, col, target,
            $"Pivot = {Fmt(pivot)} (row {pivotRow + 1}, column {col + 1}). The entry {place} it, in row {target + 1}, is {Fmt(entry)}. " +
            $"To make it 0, {how}."));
    }

    // ------------------------------------------------------------------
    // Small helper methods
    // ------------------------------------------------------------------
    private static string CompletedText(ReductionMode mode) =>
        mode == ReductionMode.Ref
            ? "Row echelon form reached: every pivot is a Leading One (1), each pivot is to the right of the pivot above it, and all entries below the pivots are 0."
            : "Reduced row echelon form reached: every pivot is 1 and it is the only non-zero entry in its column.";

    private static bool IsZero(double value) => Math.Abs(value) < Epsilon;

    private static bool RowCoefficientsAreZero(double[,] a, int row, int variableCount)
    {
        for (int c = 0; c < variableCount; c++)
            if (!IsZero(a[row, c])) return false;
        return true;
    }

    private static SolverStep Snapshot(double[,] a, string operation, int? pivotRow,
        int? pivotColumn, int? targetRow, string explanation) =>
        new SolverStep((double[,])a.Clone(), operation, pivotRow, pivotColumn, targetRow, explanation);

    private static void SwapRows(double[,] a, int row1, int row2)
    {
        for (int c = 0; c < a.GetLength(1); c++)
        {
            double temp = a[row1, c];
            a[row1, c] = a[row2, c];
            a[row2, c] = temp;
        }
    }

    // Replace tiny numbers such as 1e-16 by an exact zero.
    private static void Clean(double[,] a, int row, int col)
    {
        if (Math.Abs(a[row, col]) < Epsilon) a[row, col] = 0;
    }

    // Parameter names: "t" if there is one free variable, otherwise t1, t2, t3 ...
    private static string[] MakeParameterNames(int count)
    {
        var names = new string[count];
        for (int i = 0; i < count; i++)
            names[i] = count == 1 ? "t" : "t" + (i + 1);
        return names;
    }

    // Writes row r of the matrix as an equation, e.g. "2y + 3z = 6".
    public static string EquationText(double[,] a, int row, List<string> names)
    {
        var parts = new List<string>();
        for (int c = 0; c < names.Count; c++)
        {
            double coefficient = a[row, c];
            if (IsZero(coefficient)) continue;
            AppendTerm(parts, coefficient, names[c]);
        }
        string left = parts.Count == 0 ? "0" : string.Join(" ", parts);
        return $"{left} = {Fmt(a[row, names.Count])}";
    }

    // Writes  constant + c1*t1 + c2*t2 ...  e.g. "3 - 2t" or "(1/2) + t1 - 3t2".
    public static string ExpressionText(double[] expression, string[] parameterNames)
    {
        var parts = new List<string>();
        if (!IsZero(expression[0])) parts.Add(Fmt(expression[0]));
        for (int k = 1; k < expression.Length; k++)
        {
            if (IsZero(expression[k])) continue;
            AppendTerm(parts, expression[k], parameterNames[k - 1]);
        }
        if (parts.Count == 0) return "0";
        return string.Join(" ", parts);
    }

    // Adds a term like "+ 2y", "- z" or "x" to a list of text pieces.
    private static void AppendTerm(List<string> parts, double coefficient, string name)
    {
        bool first = parts.Count == 0;
        string sign = coefficient < 0 ? "-" : "+";
        double size = Math.Abs(coefficient);
        string number = Math.Abs(size - 1) < Epsilon ? "" : Fmt(size);
        if (number.Contains('/')) number = "(" + number + ")";
        string term = number + name;

        if (first) parts.Add(coefficient < 0 ? "-" + term : term);
        else parts.Add(sign + " " + term);
    }

    // Formats a number for the screen: integers as "3", simple fractions as "3/2", otherwise 4 decimals.
    public static string Fmt(double value)
    {
        if (Math.Abs(value) < Epsilon) return "0";

        double rounded = Math.Round(value);
        if (Math.Abs(value - rounded) < 1e-9)
            return ((long)rounded).ToString(CultureInfo.InvariantCulture);

        for (int denominator = 2; denominator <= 100; denominator++)
        {
            double numerator = value * denominator;
            if (Math.Abs(numerator - Math.Round(numerator)) < 1e-7)
                return ((long)Math.Round(numerator)).ToString(CultureInfo.InvariantCulture) + "/" + denominator;
        }
        return Math.Round(value, 4).ToString("0.####", CultureInfo.InvariantCulture);
    }
}
