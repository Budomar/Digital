using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Win32;
using Digital.Services;

namespace Digital
{
    public partial class ImportPage : Page
    {
        private readonly DatabaseService _dbService;
        private string? SelectedFilePath;
        private string? SelectedBoilersFilePath;

        public ImportPage()
        {
            InitializeComponent();
            _dbService = new DatabaseService();
            this.Unloaded += Page_Unloaded;
        }

        private void BtnSelectFile_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var dialog = new OpenFileDialog
                {
                    Filter = "Excel Files|*.xlsx;*.xls",
                    Title = "Выберите файл с радиаторами"
                };

                if (dialog.ShowDialog() == true)
                {
                    SelectedFilePath = dialog.FileName;
                    FileNameText.Text = System.IO.Path.GetFileName(SelectedFilePath);
                    Log($"Выбран файл радиаторов: {SelectedFilePath}");
                }
            }
            catch (Exception ex)
            {
                Log($"Ошибка выбора файла: {ex.Message}");
                MessageBox.Show($"Ошибка выбора файла: {ex.Message}", "Ошибка", 
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async void BtnImport_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (string.IsNullOrEmpty(SelectedFilePath))
                {
                    LogText.Text = "Сначала выберите файл Excel!";
                    return;
                }

                SetButtonsEnabled(false);
                LogText.Text = "Начинаю импорт радиаторов...";

                var importService = new ImportService(_dbService);
                var result = await System.Threading.Tasks.Task.Run(() => 
                    importService.ImportRadiators(SelectedFilePath));

                LogText.Text = result;
                Log($"Импорт радиаторов завершён");
                RefreshAllPages();

                MessageBox.Show("Импорт радиаторов завершён!", "Успех", 
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                Log($"Ошибка импорта радиаторов: {ex.Message}");
                LogText.Text = $"ОШИБКА: {ex.Message}";
                MessageBox.Show($"Ошибка импорта: {ex.Message}", "Ошибка", 
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                SetButtonsEnabled(true);
            }
        }

        private void BtnSelectBoilers_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var dialog = new OpenFileDialog
                {
                    Filter = "Excel Files|*.xlsx;*.xls",
                    Title = "Выберите файл характеристик котлов"
                };

                if (dialog.ShowDialog() == true)
                {
                    SelectedBoilersFilePath = dialog.FileName;
                    BoilersFileNameText.Text = System.IO.Path.GetFileName(SelectedBoilersFilePath);
                    Log($"Выбран файл котлов: {SelectedBoilersFilePath}");
                }
            }
            catch (Exception ex)
            {
                Log($"Ошибка выбора файла: {ex.Message}");
                MessageBox.Show($"Ошибка выбора файла: {ex.Message}", "Ошибка", 
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async void BtnImportBoilers_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (string.IsNullOrEmpty(SelectedBoilersFilePath))
                {
                    LogText.Text = "Сначала выберите файл котлов!";
                    return;
                }

                SetButtonsEnabled(false);
                LogText.Text = "Начинаю импорт котлов...";

                var importService = new ImportService(_dbService);
                var result = await System.Threading.Tasks.Task.Run(() => 
                    importService.ImportBoilers(SelectedBoilersFilePath));

                LogText.Text = result;
                Log($"Импорт котлов завершён");
                RefreshAllPages();

                MessageBox.Show("Импорт котлов завершён!", "Успех", 
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                Log($"Ошибка импорта котлов: {ex.Message}");
                LogText.Text = $"ОШИБКА: {ex.Message}";
                MessageBox.Show($"Ошибка импорта: {ex.Message}", "Ошибка", 
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                SetButtonsEnabled(true);
            }
        }

        private void RefreshAllPages()
        {
            try
            {
                if (Application.Current.MainWindow is MainWindow mainWindow)
                {
                    if (mainWindow.ContentArea?.Content is RadiatorsPage radiatorsPage)
                    {
                        radiatorsPage.RefreshProducts();
                        Log("Страница радиаторов обновлена");
                    }
                    
                    if (mainWindow.ContentArea?.Content is BoilersPage boilersPage)
                    {
                        boilersPage.RefreshProducts();
                        Log("Страница котлов обновлена");
                    }
                    
                    if (mainWindow.ContentArea?.Content is Frame frame)
                    {
                        if (frame.Content is HomePage homePage)
                        {
                            homePage.LoadStats();
                            Log("Главная страница обновлена");
                        }
                    }
                    else if (mainWindow.ContentArea?.Content is HomePage homePageDirect)
                    {
                        homePageDirect.LoadStats();
                        Log("Главная страница обновлена");
                    }
                }
            }
            catch (Exception ex)
            {
                Log($"Ошибка обновления страниц: {ex.Message}");
            }
        }

        private void SetButtonsEnabled(bool enabled)
        {
            try
            {
                Dispatcher.Invoke(() =>
                {
                    foreach (var button in FindVisualChildren<Button>(this))
                    {
                        if (button.Content?.ToString() == "Импортировать" || 
                            button.Content?.ToString() == "Импортировать котлы")
                        {
                            button.IsEnabled = enabled;
                        }
                    }
                });
            }
            catch (Exception ex)
            {
                Log($"Ошибка блокировки кнопок: {ex.Message}");
            }
        }

        private static IEnumerable<T> FindVisualChildren<T>(DependencyObject depObj) where T : DependencyObject
        {
            if (depObj == null) yield break;

            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(depObj); i++)
            {
                var child = VisualTreeHelper.GetChild(depObj, i);
                if (child != null && child is T t)
                {
                    yield return t;
                }

                foreach (var childOfChild in FindVisualChildren<T>(child))
                {
                    yield return childOfChild;
                }
            }
        }

        private void Log(string message)
        {
            System.Diagnostics.Debug.WriteLine($"[ImportPage] {message}");
            System.Console.WriteLine($"[ImportPage] {message}");
        }

        private void ClearSelectedFiles()
        {
            SelectedFilePath = null;
            FileNameText.Text = "Файл не выбран";
            SelectedBoilersFilePath = null;
            BoilersFileNameText.Text = "Файл не выбран";
        }

        private void Page_Unloaded(object sender, RoutedEventArgs e)
        {
            ClearSelectedFiles();
            Log("Страница импорта закрыта");
        }
    }
}