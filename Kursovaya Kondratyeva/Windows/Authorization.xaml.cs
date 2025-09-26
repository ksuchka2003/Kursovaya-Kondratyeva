using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace Kursovaya_Kondratyeva.Windows
{
    /// <summary>
    /// Логика взаимодействия для Authorization.xaml
    /// </summary>
    public partial class Authorization : Window
    {
        public Authorization()
        {
            InitializeComponent();
            Loaded += (s, e) => UsernameBox.Focus();
        }
        private void LoginButton_Click(object sender, RoutedEventArgs e)
            {
                if (string.IsNullOrWhiteSpace(UsernameBox.Text) ||
                    string.IsNullOrWhiteSpace(PasswordBox.Password))
                {
                    MessageBox.Show("Заполните все поля", "Ошибка",
                                    MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

               
               var mainWindow = new MainGallery();
               mainWindow.Show();
               this.Close();
            }

        private void RegisterLink_Click(object sender, RoutedEventArgs e)
        {
            var regWindow = new Registration();
            regWindow.Show();
            this.Close();
        }
    }
    }

