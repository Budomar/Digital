using System.Windows;

namespace Digital
{
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
            // Инициализация базы данных при запуске
            var db = new Services.DatabaseService();
            db.InitializeDatabase();
        }
    }
}