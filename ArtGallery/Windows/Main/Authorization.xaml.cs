using ArtGallery.Data;
using ArtGallery.Windows.Main;
using Microsoft.EntityFrameworkCore;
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

namespace ArtGallery.Windows
{
    /// <summary>
    /// Логика взаимодействия для Authorization.xaml
    /// </summary>
    public partial class Authorization : Window
    {
        private readonly ApplicationDbContext _context;

        public Authorization()
        {
            InitializeComponent();
            _context = new ApplicationDbContext();
        }

        private void LoginButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                string username = UsernameBox.Text.Trim();
                string password = PasswordBox.Password;

                // Проверка введенных данных
                if (string.IsNullOrEmpty(username))
                {
                    MessageBox.Show("Введите логин", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (string.IsNullOrEmpty(password))
                {
                    MessageBox.Show("Введите пароль", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                // Поиск пользователя в базе данных
                var user = _context.Users
                    .Include(u => u.Role)
                    .FirstOrDefault(u => u.Username == username || u.Email == username);

                if (user == null)
                {
                    MessageBox.Show("Пользователь с таким логином/email не найден", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                // Проверка пароля
                if (!Verification.VerifyPassword(password, user.PasswordHash))
                {
                    MessageBox.Show("Неверный пароль", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                // Успешная авторизация
                ArtGallery.Data.Application.CurrentUser = user;

               
                ArtGallery.Data.Application.LoadUserAvatar();
                // Открываем главное окно
                var mainWindow = new MainGallery();
                mainWindow.Show();
                this.Close();
                // Закрываем окно авторизации

            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при авторизации: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void RegisterLink_Click(object sender, RoutedEventArgs e)
        {
            // Открываем окно регистрации
            var registrationWindow = new Registration();
            registrationWindow.Show();

            // Закрываем текущее окно
            this.Close();
        }

        // Дополнительные методы для улучшения UX
        private void UsernameBox_GotFocus(object sender, RoutedEventArgs e)
        {
            if (UsernameBox.Text == "Логин")
            {
                UsernameBox.Text = "";
            }
        }

        private void UsernameBox_LostFocus(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(UsernameBox.Text))
            {
                UsernameBox.Text = "Логин";
            }
        }

        private void PasswordBox_GotFocus(object sender, RoutedEventArgs e)
        {
            // Можно добавить логику для placeholder пароля если нужно
        }

        // Обработка нажатия Enter в поле логина
        private void UsernameBox_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
        {
            if (e.Key == System.Windows.Input.Key.Enter)
            {
                PasswordBox.Focus();
            }
        }

        // Обработка нажатия Enter в поле пароля
        private void PasswordBox_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
        {
            if (e.Key == System.Windows.Input.Key.Enter)
            {
                LoginButton_Click(sender, e);
            }
        }
    }
}

