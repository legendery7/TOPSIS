using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace TOPSIS
{
    public partial class MainForm : Form
    {
        private const string DataFilePath = "data.txt";
        private SortOrder currentSortOrder = SortOrder.None;

        public MainForm()
        {
            InitializeComponent();
            InitializeDataGridView();
            InitializeResultGridView();
            LoadDataFromFile();
        }

        private void InitializeDataGridView()
        {
            dataGridView.AutoGenerateColumns = false;
            dataGridView.AllowUserToAddRows = false;
            dataGridView.AllowUserToDeleteRows = true;

            dataGridView.Columns.Add(new DataGridViewTextBoxColumn() { HeaderText = "Модель", DataPropertyName = "Name", Name = "Model", AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill });
            dataGridView.Columns.Add(new DataGridViewTextBoxColumn() { HeaderText = "Цена", DataPropertyName = "Price", Name = "Price", AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill });
            dataGridView.Columns.Add(new DataGridViewTextBoxColumn() { HeaderText = "Производительность", DataPropertyName = "Performance", Name = "Performance", AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill });
            dataGridView.Columns.Add(new DataGridViewTextBoxColumn() { HeaderText = "Время работы", DataPropertyName = "BatteryLife", Name = "BatteryLife", AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill });
            dataGridView.Columns.Add(new DataGridViewTextBoxColumn() { HeaderText = "Вес", DataPropertyName = "Weight", Name = "Weight", AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill });

            LoadSampleData();
        }

        private void InitializeResultGridView()
        {
            resultGridView.AutoGenerateColumns = false;
            resultGridView.AllowUserToAddRows = false;
            resultGridView.AllowUserToDeleteRows = false;
            resultGridView.ReadOnly = true;

            resultGridView.Columns.Add(new DataGridViewTextBoxColumn() { HeaderText = "Модель", DataPropertyName = "ModelName", Name = "ModelName", AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill });
            resultGridView.Columns.Add(new DataGridViewTextBoxColumn() { HeaderText = "Расстояние до идеала", DataPropertyName = "DistanceToIdeal", Name = "DistanceToIdeal", AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill });
            resultGridView.Columns.Add(new DataGridViewTextBoxColumn() { HeaderText = "Расстояние до антиидеала", DataPropertyName = "DistanceToAntiIdeal", Name = "DistanceToAntiIdeal", AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill });
            resultGridView.Columns.Add(new DataGridViewTextBoxColumn() { HeaderText = "Коэффициент близости", DataPropertyName = "ClosenessCoefficient", Name = "ClosenessCoefficient", AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill });
            resultGridView.Columns.Add(new DataGridViewTextBoxColumn() { HeaderText = "Ранг", DataPropertyName = "Rank", Name = "Rank", AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill });
        }

        private void LoadSampleData()
        {
            var cameras = new List<Model>
            {
                new Model { Name = "Canon EOS R5", Price = 3899, Performance = 45, BatteryLife = 490, Weight = 738 },
                new Model { Name = "Sony A7 IV", Price = 2499, Performance = 33, BatteryLife = 580, Weight = 659 },
                new Model { Name = "Nikon Z7 II", Price = 2999, Performance = 45, BatteryLife = 420, Weight = 705 },
                new Model { Name = "Fujifilm X-T5", Price = 1699, Performance = 40, BatteryLife = 580, Weight = 557 },
                new Model { Name = "Panasonic Lumix S5 II", Price = 1999, Performance = 24, BatteryLife = 370, Weight = 740 },
                new Model { Name = "Olympus OM-D E-M1 III", Price = 1799, Performance = 20, BatteryLife = 420, Weight = 580 },
                new Model { Name = "Leica Q2", Price = 5495, Performance = 47, BatteryLife = 370, Weight = 718 },
                new Model { Name = "Hasselblad X1D II 50C", Price = 5750, Performance = 50, BatteryLife = 420, Weight = 766 }
            };

            var bindingSource = new BindingSource(cameras, null);
            dataGridView.DataSource = bindingSource;

            txtPriceWeight.Text = "0,4";
            txtPerformanceWeight.Text = "0,3";
            txtBatteryWeight.Text = "0,1";
            txtWeightWeight.Text = "0,2";

            cmbPriceType.SelectedIndex = 0;
            cmbPerformanceType.SelectedIndex = 1;
            cmbBatteryType.SelectedIndex = 1;
            cmbWeightType.SelectedIndex = 0;
        }

        private void btnCalculate_Click(object sender, EventArgs e)
        {
            try
            {
                List<string> errors = new List<string>();

                if (!double.TryParse(txtPriceWeight.Text, out double priceWeight))
                    errors.Add("Некорректный вес для цены");

                if (!double.TryParse(txtPerformanceWeight.Text, out double performanceWeight))
                    errors.Add("Некорректный вес для производительности");

                if (!double.TryParse(txtBatteryWeight.Text, out double batteryWeight))
                    errors.Add("Некорректный вес для времени работы");

                if (!double.TryParse(txtWeightWeight.Text, out double weightWeight))
                    errors.Add("Некорректный вес для веса устройства");

                if (errors.Count > 0)
                {
                    MessageBox.Show(string.Join("\n", errors), "Ошибки ввода", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                double[] weights = new double[] { priceWeight, performanceWeight, batteryWeight, weightWeight };

                if (Math.Abs(weights.Sum() - 1.0) > 0.0001)
                {
                    MessageBox.Show("Сумма весов должна быть равна 1.0", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                string[] criteriaTypes = new string[]
                {
                    cmbPriceType.SelectedItem?.ToString() ?? "Затрата",
                    cmbPerformanceType.SelectedItem?.ToString() ?? "Выгода",
                    cmbBatteryType.SelectedItem?.ToString() ?? "Выгода",
                    cmbWeightType.SelectedItem?.ToString() ?? "Затрата"
                };

                var models = new List<Model>();
                foreach (DataGridViewRow row in dataGridView.Rows)
                {
                    if (!row.IsNewRow)
                    {
                        try
                        {
                            models.Add(new Model
                            {
                                Name = row.Cells["Model"].Value?.ToString() ?? "Unknown",
                                Price = Convert.ToDouble(row.Cells["Price"].Value),
                                Performance = Convert.ToDouble(row.Cells["Performance"].Value),
                                BatteryLife = Convert.ToDouble(row.Cells["BatteryLife"].Value),
                                Weight = Convert.ToDouble(row.Cells["Weight"].Value)
                            });
                        }
                        catch (Exception ex)
                        {
                            MessageBox.Show($"Ошибка в строке модели {row.Cells["Model"].Value}: {ex.Message}", "Ошибка данных", MessageBoxButtons.OK, MessageBoxIcon.Error);
                            return;
                        }
                    }
                }

                var topsis = new TOPSISMethod();
                var results = topsis.Calculate(models, weights, criteriaTypes);

                DisplayResults(results);
                SaveDataToFile();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Критическая ошибка: {ex.Message}", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void DisplayResults(List<TOPSISResult> results)
        {
            BindingSource bindingSource = new BindingSource();
            bindingSource.DataSource = results;
            resultGridView.DataSource = bindingSource;
        }

        private void SaveDataToFile()
        {
            try
            {
                using (StreamWriter writer = new StreamWriter(DataFilePath))
                {
                    writer.WriteLine(txtPriceWeight.Text);
                    writer.WriteLine(txtPerformanceWeight.Text);
                    writer.WriteLine(txtBatteryWeight.Text);
                    writer.WriteLine(txtWeightWeight.Text);

                    writer.WriteLine(cmbPriceType.SelectedIndex);
                    writer.WriteLine(cmbPerformanceType.SelectedIndex);
                    writer.WriteLine(cmbBatteryType.SelectedIndex);
                    writer.WriteLine(cmbWeightType.SelectedIndex);

                    foreach (DataGridViewRow row in dataGridView.Rows)
                    {
                        if (!row.IsNewRow)
                        {
                            writer.WriteLine(row.Cells["Model"].Value?.ToString() ?? "Unknown");
                            writer.WriteLine(row.Cells["Price"].Value);
                            writer.WriteLine(row.Cells["Performance"].Value);
                            writer.WriteLine(row.Cells["BatteryLife"].Value);
                            writer.WriteLine(row.Cells["Weight"].Value);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при сохранении в файл: {ex.Message}", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void LoadDataFromFile()
        {
            if (File.Exists(DataFilePath))
            {
                try
                {
                    using (StreamReader reader = new StreamReader(DataFilePath))
                    {
                        txtPriceWeight.Text = reader.ReadLine();
                        txtPerformanceWeight.Text = reader.ReadLine();
                        txtBatteryWeight.Text = reader.ReadLine();
                        txtWeightWeight.Text = reader.ReadLine();

                        cmbPriceType.SelectedIndex = int.Parse(reader.ReadLine());
                        cmbPerformanceType.SelectedIndex = int.Parse(reader.ReadLine());
                        cmbBatteryType.SelectedIndex = int.Parse(reader.ReadLine());
                        cmbWeightType.SelectedIndex = int.Parse(reader.ReadLine());

                        var models = new List<Model>();
                        while (!reader.EndOfStream)
                        {
                            models.Add(new Model
                            {
                                Name = reader.ReadLine(),
                                Price = double.Parse(reader.ReadLine()),
                                Performance = double.Parse(reader.ReadLine()),
                                BatteryLife = double.Parse(reader.ReadLine()),
                                Weight = double.Parse(reader.ReadLine())
                            });
                        }

                        dataGridView.DataSource = new BindingSource(models, null);
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка при загрузке из файла: {ex.Message}", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

       

        private void btnAdd_Click(object sender, EventArgs e)
        {
            BindingSource bindingSource = (BindingSource)dataGridView.DataSource;
            if (bindingSource == null)
            {
                bindingSource = new BindingSource();
                dataGridView.DataSource = bindingSource;
            }

            bindingSource.Add(new Model());
        }

        private void btnRemove_Click(object sender, EventArgs e)
        {
            if (dataGridView.SelectedRows.Count > 0)
            {
                BindingSource bindingSource = (BindingSource)dataGridView.DataSource;
                foreach (DataGridViewRow selectedRow in dataGridView.SelectedRows)
                {
                    bindingSource.RemoveAt(selectedRow.Index);
                }
            }
            else
            {
                MessageBox.Show("Пожалуйста, выберите строку для удаления.", "Удаление строки", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        private void btnSort_Click(object sender, EventArgs e)
        {
            // Get the current data source.
            BindingSource bindingSource = (BindingSource)resultGridView.DataSource;
            if (bindingSource == null || bindingSource.Count == 0) return;

            List<TOPSISResult> resultList = bindingSource.List.Cast<TOPSISResult>().ToList();

            // Sort based on the current sort order.
            switch (currentSortOrder)
            {
                case SortOrder.None:
                    // Sort by the order in which the models were entered in the first DataGridView.
                    // Get the original model names from the first DataGridView.
                    List<string> originalModelNames = dataGridView.Rows.Cast<DataGridViewRow>()
                        .Where(row => !row.IsNewRow)
                        .Select(row => row.Cells["Model"].Value?.ToString())
                        .ToList();

                    // Create a dictionary to map model names to their original index.
                    Dictionary<string, int> modelIndexMap = originalModelNames.Select((name, index) => new { name, index })
                        .ToDictionary(x => x.name, x => x.index);

                    // Sort the resultList based on the original index of the model.
                    resultList = resultList.OrderBy(r => modelIndexMap.ContainsKey(r.ModelName) ? modelIndexMap[r.ModelName] : int.MaxValue).ToList();

                    btnSort.Text = "По возрастанию";
                    currentSortOrder = SortOrder.Ascending;
                    break;

                case SortOrder.Ascending:
                    // Sort by closeness coefficient in ascending order.
                    resultList = resultList.OrderBy(r => r.ClosenessCoefficient).ToList();
                    btnSort.Text = "По убыванию";
                    currentSortOrder = SortOrder.Descending;
                    break;

                case SortOrder.Descending:
                    // Sort by closeness coefficient in descending order.
                    resultList = resultList.OrderByDescending(r => r.ClosenessCoefficient).ToList();
                    btnSort.Text = "По порядку";
                    currentSortOrder = SortOrder.None;
                    break;
            }

            // Update the DataGridView with the sorted data.
            DisplayResults(resultList);
        }

        private void label9_Click(object sender, EventArgs e)
        {
            MessageBox.Show("Программа была разработа\nАлексеевым Михаилом из 12002205\n" +
                "\n2025г", "Автор программы");
        }
    }

    public class Model
    {
        public string Name { get; set; }
        public double Price { get; set; }
        public double Performance { get; set; }
        public double BatteryLife { get; set; }
        public double Weight { get; set; }
    }

    public class TOPSISResult
    {
        public string ModelName { get; set; }
        public double DistanceToIdeal { get; set; }
        public double DistanceToAntiIdeal { get; set; }
        public double ClosenessCoefficient { get; set; }
        public int Rank { get; set; }
        public int Order { get; set; }
    }

    public class TOPSISMethod
    {
        public List<TOPSISResult> Calculate(List<Model> models, double[] weights, string[] criteriaTypes)
        {
            if (models == null || models.Count == 0)
                throw new ArgumentException("Список моделей не может быть пустым");

            if (weights.Length != 4 || criteriaTypes.Length != 4)
                throw new ArgumentException("Неверное количество весов или типов критериев");

            // Нормализация матрицы
            var normalizedMatrix = NormalizeMatrix(models);

            // Взвешивание нормализованной матрицы
            var weightedMatrix = WeightMatrix(normalizedMatrix, weights);

            // Определение идеального и антиидеального решений
            var (idealSolution, antiIdealSolution) = DetermineSolutions(weightedMatrix, criteriaTypes);

            // Расчет расстояний
            var distances = CalculateDistances(weightedMatrix, idealSolution, antiIdealSolution);

            // Расчет коэффициентов близости и ранжирование
            var results = CalculateClosenessCoefficient(distances, models);

            return results;
        }

        private List<double[]> NormalizeMatrix(List<Model> models)
        {
            var normalizedMatrix = new List<double[]>();
            int criteriaCount = 4;

            // Вычисляем сумму квадратов для каждого критерия
            double[] sumOfSquares = new double[criteriaCount];
            foreach (var model in models)
            {
                sumOfSquares[0] += Math.Pow(model.Price, 2);
                sumOfSquares[1] += Math.Pow(model.Performance, 2);
                sumOfSquares[2] += Math.Pow(model.BatteryLife, 2);
                sumOfSquares[3] += Math.Pow(model.Weight, 2);
            }

            // Нормализуем значения
            foreach (var model in models)
            {
                double[] normalizedValues = new double[criteriaCount];
                normalizedValues[0] = model.Price / Math.Sqrt(sumOfSquares[0]);
                normalizedValues[1] = model.Performance / Math.Sqrt(sumOfSquares[1]);
                normalizedValues[2] = model.BatteryLife / Math.Sqrt(sumOfSquares[2]);
                normalizedValues[3] = model.Weight / Math.Sqrt(sumOfSquares[3]);

                normalizedMatrix.Add(normalizedValues);
            }

            return normalizedMatrix;
        }

        private List<double[]> WeightMatrix(List<double[]> normalizedMatrix, double[] weights)
        {
            var weightedMatrix = new List<double[]>();

            foreach (var row in normalizedMatrix)
            {
                double[] weightedRow = new double[row.Length];
                for (int i = 0; i < row.Length; i++)
                {
                    weightedRow[i] = row[i] * weights[i];
                }
                weightedMatrix.Add(weightedRow);
            }

            return weightedMatrix;
        }

        private (double[] ideal, double[] antiIdeal) DetermineSolutions(List<double[]> weightedMatrix, string[] criteriaTypes)
        {
            int criteriaCount = weightedMatrix[0].Length;
            double[] idealSolution = new double[criteriaCount];
            double[] antiIdealSolution = new double[criteriaCount];

            for (int i = 0; i < criteriaCount; i++)
            {
                var columnValues = weightedMatrix.Select(row => row[i]).ToArray();

                if (criteriaTypes[i] == "Выгода")
                {
                    idealSolution[i] = columnValues.Max();
                    antiIdealSolution[i] = columnValues.Min();
                }
                else
                {
                    idealSolution[i] = columnValues.Min();
                    antiIdealSolution[i] = columnValues.Max();
                }
            }

            return (idealSolution, antiIdealSolution);
        }

        private List<(double toIdeal, double toAntiIdeal)> CalculateDistances(
            List<double[]> weightedMatrix, double[] idealSolution, double[] antiIdealSolution)
        {
            var distances = new List<(double, double)>();

            foreach (var row in weightedMatrix)
            {
                double sumIdeal = 0;
                double sumAntiIdeal = 0;

                for (int i = 0; i < row.Length; i++)
                {
                    sumIdeal += Math.Pow(row[i] - idealSolution[i], 2);
                    sumAntiIdeal += Math.Pow(row[i] - antiIdealSolution[i], 2);
                }

                distances.Add((Math.Sqrt(sumIdeal), Math.Sqrt(sumAntiIdeal)));
            }

            return distances;
        }

        private List<TOPSISResult> CalculateClosenessCoefficient(
            List<(double toIdeal, double toAntiIdeal)> distances, List<Model> models)
        {
            var results = new List<TOPSISResult>();

            // Рассчитываем коэффициенты близости
            for (int i = 0; i < distances.Count; i++)
            {
                double closeness = distances[i].toAntiIdeal / (distances[i].toIdeal + distances[i].toAntiIdeal);

                results.Add(new TOPSISResult
                {
                    ModelName = models[i].Name,
                    DistanceToIdeal = distances[i].toIdeal,
                    DistanceToAntiIdeal = distances[i].toAntiIdeal,
                    ClosenessCoefficient = closeness
                });
            }

            // Сортируем по убыванию коэффициента близости для определения ранга
            var sortedResults = results.OrderByDescending(r => r.ClosenessCoefficient).ToList();

            // Назначаем ранги (учитывая возможные одинаковые коэффициенты)
            int currentRank = 1;
            for (int i = 0; i < sortedResults.Count; i++)
            {
                if (i > 0 && Math.Abs(sortedResults[i].ClosenessCoefficient - sortedResults[i - 1].ClosenessCoefficient) < 0.0001)
                {
                    // Если текущий коэффициент равен предыдущему, назначаем тот же ранг
                    sortedResults[i].Rank = sortedResults[i - 1].Rank;
                }
                else
                {
                    sortedResults[i].Rank = currentRank;
                }

                // Порядок - это позиция в отсортированном списке + 1
                sortedResults[i].Order = i + 1;

                currentRank++;
            }

            return sortedResults;
        }
    }
}