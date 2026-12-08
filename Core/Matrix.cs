namespace MatrixSolver.Core;

public sealed class Matrix
{
    public double[,] Values { get; }
    public int Rows => Values.GetLength(0);
    public int Cols => Values.GetLength(1);

    public Matrix(double[,] values)
    {
        if (values.GetLength(0) == 0 || values.GetLength(1) == 0)
            throw new ArgumentException("A matrix must have at least one row and one column.");
        Values = (double[,])values.Clone();
    }

    public Matrix Clone() => new(Values);

    public static Matrix FromRows(IReadOnlyList<double[]> rows)
    {
        if (rows.Count == 0) throw new ArgumentException("Enter at least one row.");
        int columns = rows[0].Length;
        if (columns == 0 || rows.Any(row => row.Length != columns))
            throw new ArgumentException("Every row must contain the same number of values.");
        var values = new double[rows.Count, columns];
        for (int r = 0; r < rows.Count; r++)
            for (int c = 0; c < columns; c++)
                values[r, c] = rows[r][c];
        return new Matrix(values);
    }
}
