namespace MatrixSolver.Core;

// Which reduced form we want (also used to pick the method when solving a system).
//   Ref  = Gaussian elimination      (forward elimination + back substitution)
//   Rref = Gauss-Jordan elimination  (reduce completely, read the answer)
public enum ReductionMode { Ref, Rref }

// The three possible kinds of answer for a linear system.
public enum SolutionType { NotASystem, Unique, Infinite, NoSolution }

// One screen of the step-by-step solution.
// Values is a COPY of the matrix after the operation was done.
// PivotRow / PivotColumn / TargetRow are zero-based and are used only for highlighting.
public sealed record SolverStep(
    double[,] Values,
    string Operation,
    int? PivotRow,
    int? PivotColumn,
    int? TargetRow,
    string Explanation);

// Everything the Final Results page and the PDF export need.
public sealed class SolveResult
{
    public bool IsSystem;                       // true = Solve System, false = Reduce Matrix
    public ReductionMode Mode;
    public string Title = "";                   // e.g. "Solve System - Gaussian Elimination"
    public List<SolverStep> Steps = new();
    public double[,] FinalMatrix = new double[0, 0];
    public SolutionType Type = SolutionType.NotASystem;
    public List<string> VariableNames = new();
    public List<string> SolutionLines = new();  // "x = 2", "y = 3 - t", ...
    public string Message = "";                 // short sentence about the classification
    public List<string> ReasonLines = new();    // WHY the system is unique / infinite / has no solution

    // The first step is the original matrix and the last one is the "completed" step,
    // so the number of real operations is Steps.Count - 2.
    public int TotalSteps => Math.Max(0, Steps.Count - 2);
}
