using System.Windows;
using System.Windows.Controls;

namespace Digital
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
            ContentArea.NavigationService.Navigate(new HomePage());
        }

        private void ShowPage(Page page)
        {
            ContentArea.NavigationService.Navigate(page);
        }

        private void BtnHome_Click(object sender, RoutedEventArgs e) => ShowPage(new HomePage());
        private void BtnRadiators_Click(object sender, RoutedEventArgs e) => ShowPage(new RadiatorsPage());
        private void BtnBoilers_Click(object sender, RoutedEventArgs e) => ShowPage(new BoilersPage());
        private void BtnImport_Click(object sender, RoutedEventArgs e) => ShowPage(new ImportPage());
        private void BtnSettings_Click(object sender, RoutedEventArgs e) => ShowPage(new SettingsPage());
    }
}