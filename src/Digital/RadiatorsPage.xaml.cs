using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using Digital.Services;

namespace Digital
{
    public partial class RadiatorsPage : Page
    {
        private readonly DatabaseService _dbService;
        private ObservableCollection<ProductItem> _allProducts = new();
        private ObservableCollection<ProductItem> _filteredProducts = new();
        private ProductItem? _selectedProduct;
        private bool _isUpdatingFilters = false;

        private readonly List<ColumnConfig> _columns = new();
        private readonly Dictionary<string, ColumnConfig> _allConfigs = new();

        public RadiatorsPage()
        {
            InitializeComponent();
            _dbService = new DatabaseService();
            SetupColumnConfigs();
            LoadProducts();
            SetActiveColumns();
        }

        private void Log(string message)
        {
            System.Diagnostics.Debug.WriteLine("[RadiatorsPage] " + message);
            System.Console.WriteLine("[RadiatorsPage] " + message);
        }

        private void SetupColumnConfigs()
        {
            _columns.Add(new ColumnConfig { Id = "type", Header = "Тип", Display = "Тип", PropertyName = "Type", FilterType = "Type", DataType = ColumnDataType.DropDown, IsEnabled = true });
            _columns.Add(new ColumnConfig { Id = "article", Header = "Артикул", Display = "Артикул", PropertyName = "Article", FilterType = "Article", DataType = ColumnDataType.Text, IsEnabled = true });
            _columns.Add(new ColumnConfig { Id = "name", Header = "Наименование", Display = "Наименование", PropertyName = "Name", FilterType = "Name", DataType = ColumnDataType.Text, IsEnabled = true });
            _columns.Add(new ColumnConfig { Id = "options", Header = "Options", Display = "Options", PropertyName = "Options", FilterType = "Options", DataType = ColumnDataType.DropDown, IsEnabled = true });
            _columns.Add(new ColumnConfig { Id = "layer", Header = "Тип радиатора", Display = "Тип радиатора", PropertyName = "Layer", FilterType = "Layer", DataType = ColumnDataType.DropDown, IsEnabled = true });
            _columns.Add(new ColumnConfig { Id = "height", Header = "Высота, мм", Display = "Высота, мм", PropertyName = "HeightMm", FilterType = "HeightMm", DataType = ColumnDataType.DropDown, IsEnabled = true });
            _columns.Add(new ColumnConfig { Id = "length", Header = "Длина, мм", Display = "Длина, мм", PropertyName = "LengthMm", FilterType = "LengthMm", DataType = ColumnDataType.DropDown, IsEnabled = true });
            _columns.Add(new ColumnConfig { Id = "power", Header = "Мощность, кВт", Display = "Мощность, кВт", PropertyName = "Power", FilterType = "Power", DataType = ColumnDataType.DropDown, IsEnabled = true });

            _columns.Add(new ColumnConfig { Id = "depth", Header = "Глубина, мм", Display = "Глубина, мм", PropertyName = "DepthMm", FilterType = "DepthMm", DataType = ColumnDataType.DropDown, IsEnabled = false });
            _columns.Add(new ColumnConfig { Id = "weight", Header = "Вес нетто, кг", Display = "Вес нетто, кг", PropertyName = "Weight", FilterType = "Weight", DataType = ColumnDataType.DropDown, IsEnabled = false });
            _columns.Add(new ColumnConfig { Id = "weightGross", Header = "Вес брутто, кг", Display = "Вес брутто, кг", PropertyName = "WeightGross", FilterType = "WeightGross", DataType = ColumnDataType.DropDown, IsEnabled = false });
            _columns.Add(new ColumnConfig { Id = "heatOutputW", Header = "Теплоотдача, Вт", Display = "Теплоотдача, Вт", PropertyName = "HeatOutputW", FilterType = "HeatOutputW", DataType = ColumnDataType.DropDown, IsEnabled = false });
            _columns.Add(new ColumnConfig { Id = "volume", Header = "Объём, л", Display = "Объём, л", PropertyName = "VolumeL", FilterType = "VolumeL", DataType = ColumnDataType.DropDown, IsEnabled = false });
            _columns.Add(new ColumnConfig { Id = "gtin", Header = "GTIN", Display = "GTIN", PropertyName = "GTIN", FilterType = "GTIN", DataType = ColumnDataType.Text, IsEnabled = false });

            foreach (var col in _columns)
                _allConfigs[col.Id] = col;
        }

        private void SetActiveColumns()
        {
            foreach (var config in _allConfigs.Values)
                config.IsEnabled = _columns.Any(c => c.Id == config.Id && c.IsEnabled);
            UpdateDisplay();
        }

        private void LoadProducts()
        {
            var connStr = _dbService.GetConnectionString();
            using var conn = new Microsoft.Data.Sqlite.SqliteConnection(connStr);
            conn.Open();

            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT Id, Article, Type, Name, SpecData, RRP, Status FROM Products WHERE Type = 'Radiator' ORDER BY Article";

            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                var id = reader.GetString(0);
                var article = reader.GetString(1);
                var type = reader.GetString(2);
                var name = reader.GetString(3);
                var specData = reader.IsDBNull(4) ? "" : reader.GetString(4);
                var rrp = reader.IsDBNull(5) ? 0 : reader.GetDouble(5);
                var status = reader.GetString(6);

                var brand = name.Contains("LaggarTT", StringComparison.OrdinalIgnoreCase) ? "LaggarTT" : "METEOR";

                double? power = null, weight = null, heightMm = null, lengthMm = null, depthMm = null;
                double? weightGross = null, heatOutputW = null, volumeL = null;
                string options = "", layer = "", gtin = "";

                if (!string.IsNullOrEmpty(specData))
                {
                    try
                    {
                        var json = System.Text.Json.JsonSerializer.Deserialize<System.Text.Json.JsonDocument>(specData);
                        var root = json.RootElement;

                        if (root.TryGetProperty("HeatOutputKw", out var hk)) power = hk.GetDouble();
                        if (root.TryGetProperty("WeightNet", out var wn)) weight = wn.GetDouble();
                        if (root.TryGetProperty("Height", out var h2)) heightMm = h2.GetDouble();
                        if (root.TryGetProperty("Length", out var l)) lengthMm = l.GetDouble();
                        if (root.TryGetProperty("Depth", out var d2)) depthMm = d2.GetDouble();
                        if (root.TryGetProperty("Options", out var opt)) options = opt.GetString() ?? "";
                        if (root.TryGetProperty("Layer", out var lay)) layer = lay.GetString() ?? "";
                        if (root.TryGetProperty("WeightGross", out var wg)) weightGross = wg.GetDouble();
                        if (root.TryGetProperty("HeatOutputW", out var hw)) heatOutputW = hw.GetDouble();
                        if (root.TryGetProperty("VolumeL", out var vl)) volumeL = vl.GetDouble();
                        if (root.TryGetProperty("GTIN", out var gt)) gtin = gt.GetString() ?? "";
                    }
                    catch { }
                }

                _allProducts.Add(new ProductItem
                {
                    Id = id, Article = article, Name = name, Brand = brand, Type = "Радиатор",
                    Power = power, Weight = weight, Status = status, Price = rrp,
                    Options = options, Layer = layer, HeightMm = heightMm, LengthMm = lengthMm,
                    DepthMm = depthMm, WeightGross = weightGross, HeatOutputW = heatOutputW,
                    VolumeL = volumeL, GTIN = gtin
                });
            }

            _filteredProducts = _allProducts;
            UpdateDisplay();
        }

        private void UpdateDisplay()
        {
            if (_isUpdatingFilters) return;
            UpdateColumnCheckboxes();
            UpdateFilters();
            UpdateDataGridColumns();
            FilterProducts();
        }

        private void UpdateColumnCheckboxes()
        {
            ColumnCheckboxesPanel.Children.Clear();
            foreach (var col in _columns)
            {
                var checkbox = new CheckBox
                {
                    Content = col.Header, Tag = col.Id, IsChecked = col.IsEnabled,
                    Style = FindResource("FilterCheckBoxStyle") as Style,
                    Margin = new Thickness(5, 2, 10, 2)
                };
                checkbox.Checked += ColumnCheckbox_Changed;
                checkbox.Unchecked += ColumnCheckbox_Changed;
                ColumnCheckboxesPanel.Children.Add(checkbox);
            }
        }

        private void ColumnCheckbox_Changed(object sender, RoutedEventArgs e)
        {
            if (_isUpdatingFilters) return;
            if (sender is not CheckBox checkbox) return;
            var columnId = checkbox.Tag?.ToString();
            if (string.IsNullOrEmpty(columnId)) return;

            if (_allConfigs.TryGetValue(columnId, out var config))
                config.IsEnabled = checkbox.IsChecked == true;

            UpdateFilters();
            UpdateDataGridColumns();
            FilterProducts();
        }

        private void UpdateFilters()
        {
            if (_isUpdatingFilters) return;
            FilterPanel.Children.Clear();

            foreach (var config in _allConfigs.Values.Where(c => c.IsEnabled))
                AddFilterControl(config);

            UpdateFilterValues();
        }

        private void AddFilterControl(ColumnConfig config)
        {
            var container = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(5, 2, 10, 2) };
            var label = new TextBlock
            {
                Text = config.Display + ": ", VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 5, 0), FontSize = 12, Foreground = System.Windows.Media.Brushes.Black
            };
            container.Children.Add(label);

            if (config.DataType == ColumnDataType.DropDown)
            {
                var comboBox = new ComboBox
                {
                    Tag = config.FilterType, Width = 120,
                    Style = FindResource("FilterComboBoxStyle") as Style
                };
                comboBox.Items.Add("(все)");
                comboBox.SelectedIndex = 0;
                comboBox.SelectionChanged += FilterComboBox_Changed;
                container.Children.Add(comboBox);
            }
            else if (config.DataType == ColumnDataType.Text)
            {
                var textBox = new TextBox
                {
                    Tag = config.FilterType,
                    Style = FindResource("FilterTextBoxStyle") as Style, Width = 120
                };
                textBox.TextChanged += FilterTextBox_Changed;
                container.Children.Add(textBox);
            }

            FilterPanel.Children.Add(container);
        }

        private void UpdateFilterValues()
        {
            if (_isUpdatingFilters) return;

            foreach (var child in FilterPanel.Children)
            {
                if (child is not StackPanel panel) continue;
                var comboBox = panel.Children.OfType<ComboBox>().FirstOrDefault();
                if (comboBox == null) continue;

                var currentValue = comboBox.SelectedItem?.ToString();
                var filterType = comboBox.Tag?.ToString();
                if (string.IsNullOrEmpty(filterType)) continue;

                var config = _allConfigs.Values.FirstOrDefault(c => c.FilterType == filterType);
                if (config == null) continue;

                var distinctValues = _allProducts
                    .Select(p => GetPropertyValue(p, config.PropertyName))
                    .Where(v => v != null && !string.IsNullOrEmpty(v.ToString()))
                    .Select(v => v.ToString()!)
                    .Distinct()
                    .OrderBy(v => v)
                    .ToList();

                comboBox.SelectionChanged -= FilterComboBox_Changed;
                comboBox.Items.Clear();
                comboBox.Items.Add("(все)");
                foreach (var value in distinctValues)
                    comboBox.Items.Add(value);

                if (!string.IsNullOrEmpty(currentValue) && comboBox.Items.Contains(currentValue))
                    comboBox.SelectedItem = currentValue;
                else
                    comboBox.SelectedIndex = 0;

                comboBox.SelectionChanged += FilterComboBox_Changed;
            }
        }

        private void FilterComboBox_Changed(object sender, SelectionChangedEventArgs e)
        {
            if (_isUpdatingFilters) return;
            FilterProducts();
        }

        private void FilterTextBox_Changed(object sender, TextChangedEventArgs e)
        {
            if (_isUpdatingFilters) return;
            FilterProducts();
        }

        private void UpdateDataGridColumns()
        {
            ProductsGrid.Columns.Clear();
            foreach (var config in _allConfigs.Values.Where(c => c.IsEnabled))
            {
                var column = new DataGridTextColumn
                {
                    Header = config.Display,
                    Binding = new Binding(config.PropertyName)
                };
                column.Width = config.DataType == ColumnDataType.Text ? DataGridLength.Auto : 100;
                ProductsGrid.Columns.Add(column);
            }
        }

        private void FilterProducts()
        {
            if (_isUpdatingFilters) return;
            if (_allProducts == null || _allProducts.Count == 0)
            {
                _filteredProducts = new ObservableCollection<ProductItem>();
                ProductsGrid.ItemsSource = null;
                ProductsGrid.ItemsSource = _filteredProducts;
                return;
            }

            var query = _allProducts.AsQueryable();

            foreach (var child in FilterPanel.Children)
            {
                if (child is not StackPanel panel) continue;

                var comboBox = panel.Children.OfType<ComboBox>().FirstOrDefault();
                if (comboBox != null && comboBox.SelectedItem != null)
                {
                    var selectedValue = comboBox.SelectedItem.ToString();
                    if (selectedValue != "(все)" && !string.IsNullOrEmpty(selectedValue))
                    {
                        var filterType = comboBox.Tag?.ToString();
                        if (filterType != null)
                            query = ApplyFilter(query, filterType, selectedValue);
                    }
                }

                var textBox = panel.Children.OfType<TextBox>().FirstOrDefault();
                if (textBox != null && !string.IsNullOrEmpty(textBox.Text))
                {
                    var filterType = textBox.Tag?.ToString();
                    if (filterType != null)
                        query = ApplyFilter(query, filterType, textBox.Text);
                }
            }

            _filteredProducts = new ObservableCollection<ProductItem>(query.ToList());
            ProductsGrid.ItemsSource = null;
            ProductsGrid.ItemsSource = _filteredProducts;
        }

        private IQueryable<ProductItem> ApplyFilter(IQueryable<ProductItem> query, string filterType, string value)
        {
            try
            {
                switch (filterType)
                {
                    case "Type": return query.Where(p => p.Type == value);
                    case "Article": return query.Where(p => p.Article.Contains(value));
                    case "Name": return query.Where(p => p.Name.ToLower().Contains(value.ToLower()));
                    case "Options": return query.Where(p => p.Options == value);
                    case "Layer": return query.Where(p => p.Layer == value);
                    case "HeightMm":
                        if (double.TryParse(value, out var h))
                            return query.Where(p => p.HeightMm.HasValue && Math.Abs(p.HeightMm.Value - h) < 0.01);
                        break;
                    case "LengthMm":
                        if (double.TryParse(value, out var l))
                            return query.Where(p => p.LengthMm.HasValue && Math.Abs(p.LengthMm.Value - l) < 0.01);
                        break;
                    case "DepthMm":
                        if (double.TryParse(value, out var d))
                            return query.Where(p => p.DepthMm.HasValue && Math.Abs(p.DepthMm.Value - d) < 0.01);
                        break;
                    case "Power":
                        if (double.TryParse(value, out var p))
                            return query.Where(item => item.Power.HasValue && Math.Abs(item.Power.Value - p) < 0.01);
                        break;
                    case "Weight":
                        if (double.TryParse(value, out var w))
                            return query.Where(item => item.Weight.HasValue && Math.Abs(item.Weight.Value - w) < 0.01);
                        break;
                    case "WeightGross":
                        if (double.TryParse(value, out var wg))
                            return query.Where(item => item.WeightGross.HasValue && Math.Abs(item.WeightGross.Value - wg) < 0.01);
                        break;
                    case "HeatOutputW":
                        if (double.TryParse(value, out var ho))
                            return query.Where(item => item.HeatOutputW.HasValue && Math.Abs(item.HeatOutputW.Value - ho) < 0.01);
                        break;
                    case "VolumeL":
                        if (double.TryParse(value, out var vol))
                            return query.Where(item => item.VolumeL.HasValue && Math.Abs(item.VolumeL.Value - vol) < 0.01);
                        break;
                    case "GTIN": return query.Where(p => p.GTIN.Contains(value));
                }
            }
            catch { }
            return query;
        }

        private void ProductsGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            _selectedProduct = ProductsGrid.SelectedItem as ProductItem;
            if (_selectedProduct != null)
            {
                DetailTitle.Text = $"{_selectedProduct.Article} - {_selectedProduct.Name}";
                var extraInfo = new StringBuilder();
                if (_selectedProduct.Power.HasValue) extraInfo.AppendLine($"Мощность: {_selectedProduct.Power} кВт");
                if (_selectedProduct.Weight.HasValue) extraInfo.AppendLine($"Вес: {_selectedProduct.Weight} кг");
                if (_selectedProduct.HeightMm.HasValue) extraInfo.AppendLine($"Высота: {_selectedProduct.HeightMm} мм");
                if (_selectedProduct.LengthMm.HasValue) extraInfo.AppendLine($"Длина: {_selectedProduct.LengthMm} мм");
                if (_selectedProduct.DepthMm.HasValue) extraInfo.AppendLine($"Глубина: {_selectedProduct.DepthMm} мм");
                if (!string.IsNullOrEmpty(_selectedProduct.Options)) extraInfo.AppendLine($"Options: {_selectedProduct.Options}");
                if (!string.IsNullOrEmpty(_selectedProduct.Layer)) extraInfo.AppendLine($"Тип радиатора: {_selectedProduct.Layer}");
                if (_selectedProduct.Efficiency.HasValue) extraInfo.AppendLine($"КПД: {_selectedProduct.Efficiency}%");
                extraInfo.AppendLine($"Статус: {_selectedProduct.Status}");

                DetailInfo.Text = extraInfo.ToString();
                PriceBox.Text = _selectedProduct.Price > 0 ? _selectedProduct.Price.ToString("F2") : "";
            }
            else
            {
                DetailTitle.Text = "Выберите товар для просмотра";
                DetailInfo.Text = "";
                PriceBox.Text = "";
            }
        }

        private void BtnSavePrice_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedProduct == null)
            {
                MessageBox.Show("Выберите товар", "Предупреждение", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (double.TryParse(PriceBox.Text, out var price))
            {
                var connStr = _dbService.GetConnectionString();
                using var conn = new Microsoft.Data.Sqlite.SqliteConnection(connStr);
                conn.Open();
                using var cmd = conn.CreateCommand();
                cmd.CommandText = "UPDATE Products SET RRP = @Price WHERE Id = @Id";
                cmd.Parameters.AddWithValue("@Price", price);
                cmd.Parameters.AddWithValue("@Id", _selectedProduct.Id);
                cmd.ExecuteNonQuery();

                _selectedProduct.Price = price;
                MessageBox.Show($"Цена сохранена: {price:F2} ₽", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            else
            {
                MessageBox.Show("Введите корректную цену", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void BtnExport_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                using var wb = new ClosedXML.Excel.XLWorkbook();
                var ws = wb.Worksheets.Add("Радиаторы");

                var activeConfigs = _allConfigs.Values.Where(c => c.IsEnabled).ToList();

                int colIndex = 1;
                foreach (var config in activeConfigs)
                {
                    ws.Cell(1, colIndex).Value = config.Display;
                    colIndex++;
                }

                for (int i = 0; i < _filteredProducts.Count; i++)
                {
                    var p = _filteredProducts[i];
                    int row = i + 2;
                    colIndex = 1;
                    foreach (var config in activeConfigs)
                    {
                        var value = GetPropertyValue(p, config.PropertyName);
                        ws.Cell(row, colIndex).Value = value?.ToString() ?? "";
                        colIndex++;
                    }
                }

                var saveDialog = new Microsoft.Win32.SaveFileDialog
                {
                    Filter = "Excel Files|*.xlsx",
                    Title = "Сохранить каталог радиаторов",
                    FileName = $"Радиаторы_{DateTime.Now:yyyyMMdd_HHmmss}"
                };

                if (saveDialog.ShowDialog() == true)
                {
                    wb.SaveAs(saveDialog.FileName);
                    MessageBox.Show($"Экспорт завершён!\n{saveDialog.FileName}", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка экспорта: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private object? GetPropertyValue(ProductItem obj, string propertyName)
        {
            var prop = typeof(ProductItem).GetProperty(propertyName);
            if (prop == null) return null;
            try { return prop.GetValue(obj); }
            catch { return null; }
        }

        public void RefreshProducts()
        {
            _allProducts.Clear();
            LoadProducts();
        }
    }
}