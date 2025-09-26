using Kursovaya_Kondratyeva.Windows;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;

namespace Kursovaya_Kondratyeva
{
    /// <summary>
    /// Логика взаимодействия для App.xaml
    /// </summary>
    public partial class App : Application
    {
        private void Application_Startup(object sender, StartupEventArgs e)
        {
            // Создаем и показываем нужное окно
            var authWindow = new Authorization(); // Ваша форма авторизации
            authWindow.Show();

            // Если нужно закрыть окно после показа другого:
            // authWindow.ShowDialog();
        }
    }

}
