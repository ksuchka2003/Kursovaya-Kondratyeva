using ArtGallery.Data;


using Microsoft.EntityFrameworkCore;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;

namespace ArtGallery.Windows
{
    /// <summary>
    /// Логика взаимодействия для Registration.xaml
    /// </summary>
    public partial class Registration : Window
    {
        private readonly ApplicationDbContext _context;

        public Registration()
        {
            InitializeComponent();
            _context = new ApplicationDbContext();
        }

        private bool ValidateInput()
        {
            // Проверка никнейма
            if (string.IsNullOrWhiteSpace(UsernameTextBox.Text))
            {
                MessageBox.Show("Введите никнейм/псевдоним.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return false;
            }

            if (UsernameTextBox.Text.Length < 3)
            {
                MessageBox.Show("Никнейм должен содержать минимум 3 символа.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return false;
            }

            // Проверка имени
            if (string.IsNullOrWhiteSpace(FirstNameTextBox.Text))
            {
                MessageBox.Show("Введите имя.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return false;
            }

            // Проверка фамилии
            if (string.IsNullOrWhiteSpace(LastNameTextBox.Text))
            {
                MessageBox.Show("Введите фамилию.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return false;
            }

            // Проверка email
            if (string.IsNullOrWhiteSpace(EmailTextBox.Text) || !IsValidEmail(EmailTextBox.Text))
            {
                MessageBox.Show("Введите корректный email адрес.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return false;
            }

            // Проверка пароля
            if (PasswordBox.Password.Length < 6)
            {
                MessageBox.Show("Пароль должен содержать минимум 6 символов.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return false;
            }

            if (PasswordBox.Password != ConfirmPasswordBox.Password)
            {
                MessageBox.Show("Пароли не совпадают.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return false;
            }

            return true;
        }

        private bool IsValidEmail(string email)
        {
            try
            {
                var regex = new Regex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$");
                return regex.IsMatch(email);
            }
            catch
            {
                return false;
            }
        }

        private bool CheckIfEmailExists(string email)
        {
            return _context.Users.Any(u => u.Email == email);
        }

        private bool CheckIfUsernameExists(string username)
        {
            return _context.Users.Any(u => u.Username == username);
        }

        private async void RegisterButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (!ValidateInput())
                    return;

                // Проверка уникальности email
                if (CheckIfEmailExists(EmailTextBox.Text))
                {
                    MessageBox.Show("Пользователь с таким email уже существует.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                // Проверка уникальности никнейма
                if (CheckIfUsernameExists(UsernameTextBox.Text))
                {
                    MessageBox.Show("Пользователь с таким никнеймом уже существует.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                // Хеширование пароля
                string hashedPassword = Verification.HashPassword(PasswordBox.Password);

                // Создание пользователя (RoleId = 1 для обычного пользователя)
                var user = new ArtGallery.Data.Models.User
                {
                    Username = UsernameTextBox.Text.Trim(),
                    Email = EmailTextBox.Text.Trim(),
                    PasswordHash = hashedPassword,
                    FirstName = FirstNameTextBox.Text.Trim(),
                    LastName = LastNameTextBox.Text.Trim(),
                    RoleId = 1, // Обычный пользователь
                    CreatedAt = DateTime.UtcNow,
                    FavoritesCount = 0,
                    OrdersCount = 0,
                    TicketsCount = 0,
                    PaymentCredentials = null,
                    PhotoUrl = null
                };

                // Добавление пользователя в базу данных
                _context.Users.Add(user);
                await _context.SaveChangesAsync();

                MessageBox.Show("Регистрация прошла успешно! Теперь вы можете войти в систему.",
                    "Успех", MessageBoxButton.OK, MessageBoxImage.Information);

                // Закрытие формы регистрации и открытие окна входа
                var loginWindow = new Authorization();
                loginWindow.Show();
                this.Close();
            }
            catch (DbUpdateException ex)
            {
                MessageBox.Show($"Ошибка базы данных при регистрации: {ex.InnerException?.Message}",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при регистрации: {ex.Message}",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoginText_MouseDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            // Открытие формы входа
            var loginWindow = new Authorization();
            loginWindow.Show();
            this.Close();
        }

        // Обработчики для текстовых полей (очистка placeholder текста при фокусе)
        private void UsernameTextBox_GotFocus(object sender, RoutedEventArgs e)
        {
            if (UsernameTextBox.Text == "Введите никнейм")
            {
                UsernameTextBox.Text = "";
            }
        }

        private void UsernameTextBox_LostFocus(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(UsernameTextBox.Text))
            {
                UsernameTextBox.Text = "Введите никнейм";
            }
        }

        private void FirstNameTextBox_GotFocus(object sender, RoutedEventArgs e)
        {
            if (FirstNameTextBox.Text == "Введите имя")
            {
                FirstNameTextBox.Text = "";
            }
        }

        private void FirstNameTextBox_LostFocus(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(FirstNameTextBox.Text))
            {
                FirstNameTextBox.Text = "Введите имя";
            }
        }

        private void LastNameTextBox_GotFocus(object sender, RoutedEventArgs e)
        {
            if (LastNameTextBox.Text == "Введите фамилию")
            {
                LastNameTextBox.Text = "";
            }
        }

        private void LastNameTextBox_LostFocus(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(LastNameTextBox.Text))
            {
                LastNameTextBox.Text = "Введите фамилию";
            }
        }

        private void EmailTextBox_GotFocus(object sender, RoutedEventArgs e)
        {
            if (EmailTextBox.Text == "Введите email")
            {
                EmailTextBox.Text = "";
            }
        }

        private void EmailTextBox_LostFocus(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(EmailTextBox.Text))
            {
                EmailTextBox.Text = "Введите email";
            }
        }
    }
}
