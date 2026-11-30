using System.Globalization;
using System.Text;

namespace Gauss
{
    internal class Program
    {
        static void Main()
        {
            Task14();
        }

        #region Задание 14. Решение всех систем методом Гаусса

        /// <summary>
        /// Последовательно обрабатывает файлы ex01.txt - ex08.txt и сохраняет отдельный результат для каждого упражнения
        /// </summary>
        static void Task14()
        {
            Console.WriteLine("Решение восьми систем методом Гаусса");
            Console.WriteLine();

            string projectDirectory = Directory.GetParent(AppContext.BaseDirectory)!.Parent!.Parent!.Parent!.FullName;

            string inputDirectory = Path.Combine(projectDirectory, "input");
            string outputDirectory = Path.Combine(projectDirectory, "output");

            Directory.CreateDirectory(outputDirectory);

            Directory.CreateDirectory(outputDirectory);

            for (int exerciseNumber = 1; exerciseNumber <= 8; exerciseNumber++)
            {
                string inputPath = Path.Combine(inputDirectory, $"ex{exerciseNumber:D2}.txt");
                string outputPath = Path.Combine(outputDirectory,$"output{exerciseNumber:D2}.txt");

                try
                {
                    StringBuilder output = SolveExercise(inputPath, exerciseNumber);
                    File.WriteAllText(outputPath, output.ToString(), Encoding.UTF8);

                    Console.WriteLine(output.ToString());
                    Console.WriteLine($"Результат упражнения {exerciseNumber} сохранён: {outputPath}");
                }
                catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException || exception is FormatException || exception is ArgumentException)
                {
                    string errorMessage = $"Упражнение {exerciseNumber}. Ошибка: {exception.Message}";
                    File.WriteAllText(outputPath, errorMessage, Encoding.UTF8);
                    Console.WriteLine(errorMessage);
                }
            }
        }

        #endregion

        #region Чтение матрицы из файла

        /// <summary>
        /// Считывает размер системы и коэффициенты расширенной матрицы из текстового файла
        /// </summary>
        static double[,] ReadMatrix(string filePath)
        {
            if (!File.Exists(filePath))
                throw new FileNotFoundException($"Не найден входной файл: {filePath}");

            string fileContent = File.ReadAllText(filePath);
            string[] values = fileContent.Split( new[] { ' ', '\t', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);

            if (values.Length == 0)
                throw new FormatException("Входной файл пустой");

            if (!int.TryParse(values[0], out int size) || size <= 0)
                throw new FormatException("Первое значение должно быть положительным целым числом");

            int requiredValues = 1 + size * (size + 1);

            if (values.Length != requiredValues)
                throw new FormatException($"Для системы размера {size} требуется {size * (size + 1)} коэффициентов");

            double[,] matrix = new double[size, size + 1];
            int valueIndex = 1;

            for (int row = 0; row < size; row++)
            {
                for (int column = 0; column <= size; column++)
                {
                    if (!double.TryParse(values[valueIndex], NumberStyles.Float, CultureInfo.InvariantCulture, out matrix[row, column]))
                        throw new FormatException($"Значение {values[valueIndex]} не является корректным числом");

                    valueIndex++;
                }
            }

            return matrix;
        }

        #endregion

        #region Решение одного упражнения

        /// <summary>
        /// Решает одну систему, выводит промежуточные преобразования и возвращает полный текст результата
        /// </summary>
        static StringBuilder SolveExercise(string inputPath, int exerciseNumber)
        {
            StringBuilder output = new StringBuilder();
            double[,] originalMatrix = ReadMatrix(inputPath);
            double[,] matrix = (double[,])originalMatrix.Clone();

            AppendLine(output, $"Упражнение {exerciseNumber}");
            AppendLine(output, "Исходная расширенная матрица:");
            PrintMatrix(matrix, output);

            int rank = ForwardElimination(matrix, output);

            AppendLine(output, "Матрица после прямого хода:");
            PrintMatrix(matrix, output);

            if (IsInconsistent(matrix))
                AppendLine(output, "Система несовместна: решений не");
            else if (rank < matrix.GetLength(0))
            {
                AppendLine(output, "Система имеет бесконечно много решений");
                AppendLine(output, $"Ранг матрицы коэффициентов: {rank}");
                AppendLine(output, $"Количество неизвестных: {matrix.GetLength(0)}");
            }
            else
            {
                double[] solution = BackSubstitution(matrix, output);

                AppendLine(output, "Система имеет единственное решение");
                AppendLine(output, "Найденные неизвестные:");

                for (int i = 0; i < solution.Length; i++)
                    AppendLine(output, $"x{i + 1} = {solution[i]:F6}");

                CheckSolution(originalMatrix, solution, output);
            }

            return output;
        }

        #endregion

        #region Прямой ход метода Гаусса

        /// <summary>
        /// Приводит расширенную матрицу к ступенчатому виду и возвращает ранг матрицы коэффициентов
        /// </summary>
        static int ForwardElimination(double[,] matrix, StringBuilder output)
        {
            int rowCount = matrix.GetLength(0);
            int columnCount = matrix.GetLength(1) - 1;
            int pivotRow = 0;
            int rank = 0;

            AppendLine(output, "ПРЯМОЙ ХОД");

            for (int column = 0; column < columnCount && pivotRow < rowCount; column++)
            {
                int selectedRow = FindPivotRow(matrix, pivotRow, column);

                if (matrix[selectedRow, column] == 0)
                {
                    AppendLine(output, $"В столбце {column + 1} нет ведущего элемента. Столбец пропускается");
                    continue;
                }

                if (selectedRow != pivotRow)
                {
                    SwapRows(matrix, selectedRow, pivotRow);
                    AppendLine(output, $"Перестановка строк: Строка {pivotRow + 1} - Строка {selectedRow + 1}");
                    PrintMatrix(matrix, output);
                }

                for (int row = pivotRow + 1; row < rowCount; row++)
                {
                    double factor = matrix[row, column] / matrix[pivotRow, column];

                    if (factor == 0)
                    {
                        matrix[row, column] = 0;
                        continue;
                    }

                    for (int currentColumn = column; currentColumn <= columnCount; currentColumn++)
                        matrix[row, currentColumn] -= factor * matrix[pivotRow, currentColumn];

                    matrix[row, column] = 0;

                    AppendLine(output, $"Строка {row + 1} = Строка {row + 1} - ({factor:F6}) * Строка {pivotRow + 1}");
                    PrintMatrix(matrix, output);
                }

                pivotRow++;
                rank++;
            }

            return rank;
        }

        /// <summary>
        /// Находит строку с наибольшим по модулю элементом в выбранном столбце
        /// </summary>
        static int FindPivotRow(double[,] matrix, int startRow, int column)
        {
            int selectedRow = startRow;

            for (int row = startRow + 1; row < matrix.GetLength(0); row++)
            {
                if (Math.Abs(matrix[row, column]) > Math.Abs(matrix[selectedRow, column]))
                    selectedRow = row;
            }

            return selectedRow;
        }

        /// <summary>
        /// Меняет местами две строки матрицы
        /// </summary>
        static void SwapRows(double[,] matrix, int firstRow, int secondRow)
        {
            for (int column = 0; column < matrix.GetLength(1); column++)
            {
                double temporaryValue = matrix[firstRow, column];
                matrix[firstRow, column] = matrix[secondRow, column];
                matrix[secondRow, column] = temporaryValue;
            }
        }

        #endregion

        #region Проверка типа системы

        /// <summary>
        /// Определяет несовместность системы по строке с нулевыми коэффициентами и ненулевым свободным членом
        /// </summary>
        static bool IsInconsistent(double[,] matrix)
        {
            int rowCount = matrix.GetLength(0);
            int columnCount = matrix.GetLength(1) - 1;

            for (int row = 0; row < rowCount; row++)
            {
                bool hasNonZeroCoefficient = false;

                for (int column = 0; column < columnCount; column++)
                {
                    if (matrix[row, column] != 0)
                    {
                        hasNonZeroCoefficient = true;
                        break;
                    }
                }

                if (!hasNonZeroCoefficient && matrix[row, columnCount] != 0)
                    return true;
            }

            return false;
        }

        #endregion

        #region Обратный ход метода Гаусса

        /// <summary>
        /// Вычисляет неизвестные обратной подстановкой для системы с единственным решением
        /// </summary>
        static double[] BackSubstitution(double[,] matrix, StringBuilder output)
        {
            int size = matrix.GetLength(0);
            double[] solution = new double[size];

            AppendLine(output, "ОБРАТНЫЙ ХОД");

            for (int row = size - 1; row >= 0; row--)
            {
                double value = matrix[row, size];

                for (int column = row + 1; column < size; column++)
                    value -= matrix[row, column] * solution[column];

                solution[row] = value / matrix[row, row];
                AppendLine(output, $"Найдено x{row + 1} = {solution[row]:F6}");
            }

            return solution;
        }

        #endregion

        #region Проверка решения

        /// <summary>
        /// Подставляет найденные значения в исходную систему и вычисляет невязку Ax - b
        /// </summary>
        static void CheckSolution(double[,] originalMatrix, double[] solution, StringBuilder output)
        {
            AppendLine(output, "ПРОВЕРКА РЕШЕНИЯ");
            double maximumResidual = 0;

            for (int row = 0; row < originalMatrix.GetLength(0); row++)
            {
                double leftPart = 0;

                for (int column = 0; column < solution.Length; column++)
                    leftPart += originalMatrix[row, column] * solution[column];

                double residual = leftPart - originalMatrix[row, solution.Length];
                maximumResidual = Math.Max(maximumResidual, Math.Abs(residual));

                AppendLine(output, $"Уравнение {row + 1}: Ax - b = {residual:F10}");
            }

            AppendLine(output, $"Максимальная невязка: {maximumResidual:F10}");

            if (maximumResidual == 0)
                AppendLine(output, "Невязка равна нулю");
            else
                AppendLine(output, "Внимание: невязка не равна нулю");
        }

        #endregion

        #region Вывод матрицы

        /// <summary>
        /// Добавляет текстовую строку в результат решения
        /// </summary>
        static void AppendLine(StringBuilder output, string message)
        {
            output.AppendLine(message);
        }

        /// <summary>
        /// Выводит расширенную матрицу с разделением коэффициентов и столбца свободных членов
        /// </summary>
        static void PrintMatrix(double[,] matrix, StringBuilder output)
        {
            int rowCount = matrix.GetLength(0);
            int columnCount = matrix.GetLength(1) - 1;

            for (int row = 0; row < rowCount; row++)
            {
                for (int column = 0; column < columnCount; column++)
                    output.Append($"{matrix[row, column],12:F4}");

                output.Append(" |");
                output.AppendLine($"{matrix[row, columnCount],12:F4}");
            }

            output.AppendLine();
        }

        #endregion
    }
}
