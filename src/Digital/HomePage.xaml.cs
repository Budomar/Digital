using System.Windows.Controls;
using Digital.Services;

namespace Digital
{
    public partial class HomePage : Page
    {
        public HomePage()
        {
            InitializeComponent();
            LoadStats();
        }

        // ВАЖНО: метод должен быть public!
        public void LoadStats()
        {
            try
            {
                var db = new DatabaseService();
                var products = db.GetProductCount();
                var projects = db.GetProjectCount();
                StatsText.Text = $"Товаров: {products}\nПроектов: {projects}";
            }
            catch (System.Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[HomePage] Ошибка загрузки статистики: {ex.Message}");
                StatsText.Text = "Ошибка загрузки статистики";
            }
        }
    }
}