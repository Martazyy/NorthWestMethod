using Microsoft.Win32;
using System;
using System.Data;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows;

namespace NorthWestMethodApp
{
    /// <summary>
    /// Главное окно приложения для решения транспортной задачи 
    /// методом северо-западного угла (СЗУ).
    /// </summary>
    public partial class MainWindow : Window
    {
        private DataTable costTable;

        /// <summary>
        /// Конструктор главного окна.
        /// </summary>
        public MainWindow()
        {
            InitializeComponent();
        }

        /// <summary>
        /// Создаёт матрицу стоимостей заданного размера.
        /// </summary>
        private void BtnCreateCostMatrix_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                int n = int.Parse(TxtNumSuppliers.Text.Trim());
                int m = int.Parse(TxtNumConsumers.Text.Trim());

                if (n < 1 || m < 1)
                {
                    MessageBox.Show("Количество поставщиков и потребителей должно быть больше 0.",
                        "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                costTable = new DataTable("CostMatrix");

                for (int j = 0; j < m; j++)
                    costTable.Columns.Add($"C{j + 1}", typeof(int));

                for (int i = 0; i < n; i++)
                {
                    var row = costTable.NewRow();
                    for (int j = 0; j < m; j++)
                        row[j] = 0;
                    costTable.Rows.Add(row);
                }

                DataGridCost.ItemsSource = costTable.DefaultView;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка создания матрицы: {ex.Message}",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// Выполняет проверку корректности всех входных данных.
        /// </summary>
        private bool ValidateInputs()
        {
            if (costTable == null)
            {
                MessageBox.Show("Сначала создайте матрицу стоимостей.", "Внимание");
                return false;
            }

            if (string.IsNullOrWhiteSpace(TxtSupply.Text) || string.IsNullOrWhiteSpace(TxtDemand.Text))
            {
                MessageBox.Show("Введите запасы поставщиков и потребности потребителей.", "Ошибка");
                return false;
            }

            foreach (DataRow row in costTable.Rows)
            {
                foreach (var item in row.ItemArray)
                {
                    if (item == DBNull.Value || !int.TryParse(item.ToString(), out _))
                    {
                        MessageBox.Show("Все ячейки матрицы стоимостей должны быть заполнены целыми числами.",
                            "Ошибка валидации");
                        return false;
                    }
                }
            }
            return true;
        }

        /// <summary>
        /// Получает матрицу стоимостей из DataTable.
        /// </summary>
        private int[,] GetCost()
        {
            int n = costTable.Rows.Count;
            int m = costTable.Columns.Count;
            int[,] cost = new int[n, m];

            for (int i = 0; i < n; i++)
                for (int j = 0; j < m; j++)
                    cost[i, j] = Convert.ToInt32(costTable.Rows[i][j]);

            return cost;
        }

        /// <summary>
        /// Решает транспортную задачу методом северо-западного угла с сохранением шагов.
        /// </summary>
        private (int[,] allocation, int totalCost) SolveNorthWest(int[] supply, int[] demand, int[,] cost)
        {
            int n = supply.Length;
            int m = demand.Length;
            int[,] alloc = new int[n, m];

            int[] s = (int[])supply.Clone();
            int[] d = (int[])demand.Clone();

            int i = 0, j = 0;

            while (i < n && j < m)
            {
                int quantity = Math.Min(s[i], d[j]);
                alloc[i, j] = quantity;

                s[i] -= quantity;
                d[j] -= quantity;

                if (s[i] == 0) i++;
                if (d[j] == 0) j++;
            }

            int totalCost = CalculateTotalCost(alloc, cost);
            return (alloc, totalCost);
        }

        /// <summary>
        /// Рассчитывает общую стоимость перевозок.
        /// </summary>
        private int CalculateTotalCost(int[,] alloc, int[,] cost)
        {
            int total = 0;
            for (int i = 0; i < alloc.GetLength(0); i++)
                for (int j = 0; j < alloc.GetLength(1); j++)
                    total += alloc[i, j] * cost[i, j];
            return total;
        }

        /// <summary>
        /// Формирует подробное пошаговое решение методом северо-западного угла.
        /// </summary>
        private string GetDetailedNorthWestSolution(int[] supply, int[] demand, int[,] cost, int[,] alloc, int totalCost)
        {
            var sb = new StringBuilder();
            sb.AppendLine("=== ПОДРОБНЫЙ ХОД РЕШЕНИЯ (Северо-западный метод) ===\n");

            int n = supply.Length;
            int m = demand.Length;
            int[] s = (int[])supply.Clone();
            int[] d = (int[])demand.Clone();

            int step = 1;
            int i = 0, j = 0;

            while (i < n && j < m)
            {
                int quantity = Math.Min(s[i], d[j]);

                sb.AppendLine($"Шаг {step}:");
                sb.AppendLine($"   Заполняется ячейка: Поставщик S{i + 1} → Потребитель C{j + 1}");
                sb.AppendLine($"   Перевезено: {quantity} единиц");
                sb.AppendLine($"   Остаток поставщика S{i + 1}: {s[i]} → {s[i] - quantity}");
                sb.AppendLine($"   Остаток потребителя C{j + 1}: {d[j]} → {d[j] - quantity}");
                sb.AppendLine(new string('─', 70));

                alloc[i, j] = quantity;   // сохраняем в итоговую матрицу

                s[i] -= quantity;
                d[j] -= quantity;

                if (s[i] == 0) i++;
                if (d[j] == 0) j++;

                step++;
            }

            // Итоговая матрица распределения
            sb.AppendLine("\n=== ИТОГОВАЯ МАТРИЦА РАСПРЕДЕЛЕНИЯ ===\n");

            for (int row = 0; row < alloc.GetLength(0); row++)
            {
                sb.Append($"Поставщик S{row + 1} | ");
                for (int col = 0; col < alloc.GetLength(1); col++)
                {
                    sb.Append($"{alloc[row, col],6}");
                }
                sb.AppendLine();
            }

            sb.AppendLine($"\nОбщая стоимость перевозок: {totalCost} у.е.");

            return sb.ToString();
        }

        /// <summary>
        /// Отображает подробный результат решения.
        /// </summary>
        private void ShowDetailedResult(int[] supply, int[] demand, int[,] cost, int[,] alloc, int totalCost)
        {
            string resultText = GetDetailedNorthWestSolution(supply, demand, cost, alloc, totalCost);
            TxtResult.Text = resultText;
        }

        /// <summary>
        /// Обработчик кнопки "Решить (СЗУ)".
        /// </summary>
        private void BtnNorthWest_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (!ValidateInputs()) return;

                int[] supply = TxtSupply.Text.Split(',').Select(s => int.Parse(s.Trim())).ToArray();
                int[] demand = TxtDemand.Text.Split(',').Select(s => int.Parse(s.Trim())).ToArray();

                if (supply.Length != costTable.Rows.Count || demand.Length != costTable.Columns.Count)
                {
                    MessageBox.Show("Количество запасов или потребностей не соответствует размерам матрицы.");
                    return;
                }

                var cost = GetCost();
                var (allocation, totalCost) = SolveNorthWest(supply, demand, cost);

                ShowDetailedResult(supply, demand, cost, allocation, totalCost);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при решении задачи:\n{ex.Message}",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// Очищает все данные и поля формы.
        /// </summary>
        private void BtnClear_Click(object sender, RoutedEventArgs e)
        {
            costTable = null;
            DataGridCost.ItemsSource = null;

            TxtSupply.Clear();
            TxtDemand.Clear();
            TxtResult.Text = "";

            MessageBox.Show("Все данные успешно очищены.", "Очистка",
                MessageBoxButton.OK, MessageBoxImage.Information);
        }

        /// <summary>
        /// Загружает данные транспортной задачи из текстового файла.
        /// </summary>
        private void BtnLoadFromFile_Click(object sender, RoutedEventArgs e)
        {
            OpenFileDialog dlg = new OpenFileDialog
            {
                Filter = "Текстовый файл (*.txt)|*.txt"
            };

            if (dlg.ShowDialog() != true) return;

            try
            {
                string[] lines = File.ReadAllLines(dlg.FileName);

                if (lines.Length < 4)
                {
                    MessageBox.Show("Неверный формат файла. Минимум 4 строки.", "Ошибка");
                    return;
                }

                var sizes = lines[0].Split(',').Select(int.Parse).ToArray();
                TxtNumSuppliers.Text = sizes[0].ToString();
                TxtNumConsumers.Text = sizes[1].ToString();

                BtnCreateCostMatrix_Click(null, null);

                TxtSupply.Text = lines[1];
                TxtDemand.Text = lines[2];

                for (int i = 0; i < costTable.Rows.Count && i + 3 < lines.Length; i++)
                {
                    var values = lines[i + 3].Split(',').Select(s => int.Parse(s.Trim())).ToArray();
                    for (int j = 0; j < costTable.Columns.Count && j < values.Length; j++)
                    {
                        costTable.Rows[i][j] = values[j];
                    }
                }

                MessageBox.Show("Данные успешно загружены из файла!", "Загрузка",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки файла:\n{ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// Сохраняет результат решения в текстовый файл.
        /// </summary>
        private void BtnSaveResult_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(TxtResult.Text))
            {
                MessageBox.Show("Сначала решите задачу.", "Предупреждение");
                return;
            }

            SaveFileDialog dlg = new SaveFileDialog
            {
                Filter = "Текстовый файл (*.txt)|*.txt|Все файлы (*.*)|*.*",
                FileName = $"СЗУ_решение_{DateTime.Now:yyyy-MM-dd_HH-mm}.txt"
            };

            if (dlg.ShowDialog() == true)
            {
                try
                {
                    File.WriteAllText(dlg.FileName, TxtResult.Text, Encoding.UTF8);
                    MessageBox.Show("Решение успешно сохранено в файл!", "Сохранение",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка сохранения файла:\n{ex.Message}");
                }
            }
        }
    }
}