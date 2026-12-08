using System.Text;

namespace MatrixSolver.Core;

// Turns a SolveResult into plain text. The same text is used for
//   - the "Show All Steps" view
//   - the PDF export
public static class ReportBuilder
{
    // A matrix drawn with text, e.g.
    //   [  1   2 |  3 ]
    //   [  0   1 | -1 ]
    // If hasConstantsColumn is true a bar "|" is drawn before the last column.
    public static string MatrixToText(double[,] values, bool hasConstantsColumn, List<string>? variableNames = null)
    {
        int rows = values.GetLength(0);
        int cols = values.GetLength(1);

        // Every column gets the width of its longest number so the columns line up.
        var widths = new int[cols];
        for (int c = 0; c < cols; c++)
            for (int r = 0; r < rows; r++)
                widths[c] = Math.Max(widths[c], GaussianSolver.Fmt(values[r, c]).Length);

        // Column titles (x, y, z, Constants) are printed above a system's matrix.
        string[]? titles = null;
        if (variableNames != null)
        {
            titles = new string[cols];
            for (int c = 0; c < cols; c++)
                titles[c] = c < cols - 1 ? variableNames[c] : "Const";
            for (int c = 0; c < cols; c++)
                widths[c] = Math.Max(widths[c], titles[c].Length);
        }

        var text = new StringBuilder();
        if (titles != null)
        {
            text.Append("  ");
            for (int c = 0; c < cols; c++)
            {
                if (hasConstantsColumn && c == cols - 1) text.Append("  ");
                text.Append(titles[c].PadLeft(widths[c]));
                text.Append(' ');
            }
            text.AppendLine();
        }
        for (int r = 0; r < rows; r++)
        {
            text.Append("[ ");
            for (int c = 0; c < cols; c++)
            {
                if (hasConstantsColumn && c == cols - 1) text.Append("| ");
                text.Append(GaussianSolver.Fmt(values[r, c]).PadLeft(widths[c]));
                text.Append(' ');
            }
            text.Append(']');
            if (r < rows - 1) text.AppendLine();
        }
        return text.ToString();
    }

    // Only the steps (used by "Show All Steps").
    public static string BuildStepsText(SolveResult result)
    {
        var text = new StringBuilder();
        for (int i = 0; i < result.Steps.Count; i++)
        {
            SolverStep step = result.Steps[i];
            text.AppendLine($"Step {i + 1} of {result.Steps.Count}:  {step.Operation}");
            text.AppendLine(step.Explanation);
            text.AppendLine();
            text.AppendLine(MatrixToText(step.Values, result.IsSystem, NamesOf(result)));
            text.AppendLine();
            text.AppendLine("------------------------------------------------------------");
            text.AppendLine();
        }
        return text.ToString();
    }

    // The final answer part only (used by the Final Results page and the PDF).
    public static string BuildAnswerText(SolveResult result)
    {
        var text = new StringBuilder();
        if (result.IsSystem)
        {
            if (result.Type == SolutionType.Unique)
            {
                text.AppendLine("The system has ONE solution:");
                text.AppendLine();
                foreach (string line in result.SolutionLines) text.AppendLine(line);
            }
            else if (result.Type == SolutionType.Infinite)
            {
                text.AppendLine("The system has INFINITELY MANY solutions.");
                text.AppendLine("General solution (t can be any number):");
                text.AppendLine();
                foreach (string line in result.SolutionLines) text.AppendLine(line);
            }
            else
            {
                text.AppendLine("The system has NO solution.");
            }

            text.AppendLine();
            text.AppendLine("Why?");
            foreach (string reason in result.ReasonLines) text.AppendLine("- " + reason);
        }
        else
        {
            text.AppendLine(result.Mode == ReductionMode.Ref
                ? "The matrix was reduced to Row Echelon Form (REF)."
                : "The matrix was reduced to Reduced Row Echelon Form (RREF).");
        }
        return text.ToString();
    }

    // The complete report written to the PDF file.
    public static string BuildFullReport(SolveResult result)
    {
        var text = new StringBuilder();
        text.AppendLine("MATRIX SOLVER - Matrix Reduction & Linear Systems");
        text.AppendLine("====================================================");
        text.AppendLine("Operation: " + result.Title);
        text.AppendLine("Total steps: " + result.TotalSteps);
        text.AppendLine();
        text.AppendLine("ORIGINAL MATRIX");
        text.AppendLine(MatrixToText(result.Steps[0].Values, result.IsSystem, NamesOf(result)));
        text.AppendLine();
        text.AppendLine(result.Mode == ReductionMode.Ref ? "FINAL MATRIX (REF)" : "FINAL MATRIX (RREF)");
        text.AppendLine(MatrixToText(result.FinalMatrix, result.IsSystem, NamesOf(result)));
        text.AppendLine();
        text.AppendLine("FINAL RESULT");
        text.Append(BuildAnswerText(result));
        text.AppendLine();
        text.AppendLine("====================================================");
        text.AppendLine("ALL STEPS");
        text.AppendLine("====================================================");
        text.AppendLine();
        text.Append(BuildStepsText(result));
        return text.ToString();
    }

    // The variable names of a system, or null for a plain matrix (no titles).
    private static List<string>? NamesOf(SolveResult result) => result.IsSystem ? result.VariableNames : null;

    public static string ClassificationName(SolutionType type)
    {
        switch (type)
        {
            case SolutionType.Unique: return "Unique Solution";
            case SolutionType.Infinite: return "Infinite Solutions";
            case SolutionType.NoSolution: return "No Solution";
            default: return "Matrix Reduction";
        }
    }
}
