using ArtGallery.Data;
using ArtGallery.Data.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Win32;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media.Imaging;

namespace ArtGallery.Windows.ArtHistorian
{
    public partial class CreateExpertProfileWindow : Window
    {
        private readonly ApplicationDbContext _context;
        private ArtGallery.Data.Models.User _selectedUser;
        private bool _isCreatingNewUser = false;

        public CreateExpertProfileWindow()
        {
            InitializeComponent();
            _context = new ApplicationDbContext();
        }

        private async void SearchUserButton_Click(object sender, RoutedEventArgs e)
        {
            string username = SearchUsernameTextBox.Text.Trim();

            if (string.IsNullOrEmpty(username))
            {
                MessageBox.Show("Введите username пользователя", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            await SearchUser(username);
        }

        private async Task SearchUser(string username)
        {
            try
            {
                // Сбрасываем предыдущие результаты
                ResetSearchResults();

                var user = await _context.Users
                    .AsNoTracking()
                    .Include(u => u.ExpertProfile)
                    .FirstOrDefaultAsync(u => u.Username == username);

                if (user == null)
                {
                    UserNotFoundText.Visibility = Visibility.Visible;
                    return;
                }

                // Проверяем, не является ли пользователь уже искусствоведом
                if (user.ExpertProfile != null)
                {
                    AlreadyExpertText.Visibility = Visibility.Visible;
                    UserInfoBorder.Visibility = Visibility.Visible;
                    UserInfoText.Text = $"Пользователь: {user.Username}\nEmail: {user.Email}\nИмя: {user.FirstName} {user.LastName}";
                    return;
                }

                _selectedUser = user;
                UserInfoBorder.Visibility = Visibility.Visible;
                UserInfoText.Text = $"Пользователь: {user.Username}\nEmail: {user.Email}\nИмя: {user.FirstName} {user.LastName}";

                // Автозаполнение полей из данных пользователя
                if (string.IsNullOrEmpty(FullNameTextBox.Text))
                {
                    FullNameTextBox.Text = $"{user.FirstName} {user.LastName}".Trim();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка поиска пользователя: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ResetSearchResults()
        {
            UserInfoBorder.Visibility = Visibility.Collapsed;
            UserNotFoundText.Visibility = Visibility.Collapsed;
            AlreadyExpertText.Visibility = Visibility.Collapsed;
            _selectedUser = null;
        }

        private void MakeExpertButton_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedUser != null)
            {
                _isCreatingNewUser = false;
                MessageBox.Show("Готово к созданию профиля искусствоведа для выбранного пользователя",
                    "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        private void CreateNewUserButton_Click(object sender, RoutedEventArgs e)
        {
            _isCreatingNewUser = true;
            _selectedUser = null;
            ResetSearchResults();

            MessageBox.Show("Режим создания нового пользователя активирован. Заполните информацию об искусствоведе.",
                "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void NumberValidationTextBox(object sender, TextCompositionEventArgs e)
        {
            e.Handled = !char.IsDigit(e.Text, 0);
        }

        private async void CreateProfileButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (!ValidateInput())
                    return;

                if (_isCreatingNewUser)
                {
                    await CreateNewUserWithExpertProfile();
                }
                else if (_selectedUser != null)
                {
                    await CreateExpertProfileForExistingUser();
                }
                else
                {
                    MessageBox.Show("Выберите пользователя или создайте нового", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                MessageBox.Show("Профиль искусствоведа успешно создан!", "Успех",
                    MessageBoxButton.OK, MessageBoxImage.Information);

                DialogResult = true;
                Close();
            }
            catch (DbUpdateException dbEx)
            {
                // Детальная обработка ошибок БД
                string errorMessage = "Ошибка сохранения в базу данных:\n";

                var innerException = dbEx.InnerException;
                while (innerException != null)
                {
                    errorMessage += $"{innerException.Message}\n";
                    innerException = innerException.InnerException;
                }

                MessageBox.Show(errorMessage, "Ошибка базы данных",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка создания профиля: {ex.Message}\n\nДетали: {ex.InnerException?.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private bool ValidateInput()
        {
            if (string.IsNullOrWhiteSpace(FullNameTextBox.Text))
            {
                MessageBox.Show("Введите полное имя искусствоведа", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                return false;
            }

            if (FullNameTextBox.Text.Length > 100)
            {
                MessageBox.Show("Полное имя не должно превышать 100 символов", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                return false;
            }

            if (!string.IsNullOrEmpty(ExperienceYearsTextBox.Text))
            {
                if (!int.TryParse(ExperienceYearsTextBox.Text, out int experience) || experience < 0 || experience > 100)
                {
                    MessageBox.Show("Введите корректное количество лет опыта (0-100)", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                    return false;
                }
            }

            // Проверка длины других полей
            if (SpecializationTextBox.Text.Length > 100)
            {
                MessageBox.Show("Специализация не должна превышать 100 символов", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                return false;
            }

            if (StatusTextBox.Text.Length > 50)
            {
                MessageBox.Show("Статус не должен превышать 50 символов", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                return false;
            }

            return true;
        }

        private async Task CreateNewUserWithExpertProfile()
        {
            using var transaction = await _context.Database.BeginTransactionAsync();

            try
            {
                // Создаем нового пользователя
                var newUser = new ArtGallery.Data.Models.User
                {
                    Username = GenerateUsername(),
                    Email = GenerateEmail(),
                    PasswordHash = Verification.HashPassword("TempPassword123!"),
                    RoleId = 3, // Роль искусствоведа
                    CreatedAt = DateTime.UtcNow, // ИСПРАВЛЕНО: используем UTC
                    FirstName = GetFirstNameFromFullName(),
                    LastName = GetLastNameFromFullName(),
                    FavoritesCount = 0,
                    OrdersCount = 0,
                    TicketsCount = 0,
                    PaymentCredentials = null,
                    PhotoUrl = null
                };

                // Проверяем длину полей
                if (newUser.FirstName?.Length > 50) newUser.FirstName = newUser.FirstName.Substring(0, 50);
                if (newUser.LastName?.Length > 50) newUser.LastName = newUser.LastName.Substring(0, 50);
                if (newUser.Username.Length > 50) newUser.Username = newUser.Username.Substring(0, 50);
                if (newUser.Email.Length > 100) newUser.Email = newUser.Email.Substring(0, 100);

                _context.Users.Add(newUser);
                await _context.SaveChangesAsync();

                // Создаем профиль искусствоведа
                var expertProfile = CreateExpertProfile(newUser.UserId);
                _context.ExpertProfiles.Add(expertProfile);

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                MessageBox.Show($"Создан новый пользователь:\nUsername: {newUser.Username}\nПароль: TempPassword123!\n\nПопросите пользователя сменить пароль после первого входа.",
                    "Новый пользователь", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        private async Task CreateExpertProfileForExistingUser()
        {
            using var transaction = await _context.Database.BeginTransactionAsync();

            try
            {
                // Переподгружаем пользователя с отслеживанием изменений
                var currentUser = await _context.Users
                    .Include(u => u.ExpertProfile)
                    .FirstOrDefaultAsync(u => u.UserId == _selectedUser.UserId);

                if (currentUser == null)
                {
                    MessageBox.Show("Пользователь не найден в базе данных", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                if (currentUser.ExpertProfile != null)
                {
                    MessageBox.Show("Пользователь уже является искусствоведом", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                // Меняем роль пользователя на искусствоведа (RoleId = 3)
                currentUser.RoleId = 3;

                // Создаем профиль искусствоведа
                var expertProfile = CreateExpertProfile(currentUser.UserId);
                _context.ExpertProfiles.Add(expertProfile);

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        private ExpertProfile CreateExpertProfile(int userId)
        {
            return new ExpertProfile
            {
                UserId = userId,
                FullName = FullNameTextBox.Text.Trim(),
                Specialization = string.IsNullOrWhiteSpace(SpecializationTextBox.Text) ? null : SpecializationTextBox.Text.Trim(),
                ExperienceYears = int.TryParse(ExperienceYearsTextBox.Text, out int experience) ? experience : null,
                Status = string.IsNullOrWhiteSpace(StatusTextBox.Text) ? null : StatusTextBox.Text.Trim(),
                Bio = string.IsNullOrWhiteSpace(BioTextBox.Text) ? null : BioTextBox.Text.Trim(),
                Education = string.IsNullOrWhiteSpace(EducationTextBox.Text) ? null : EducationTextBox.Text.Trim(),
                Credentials = string.IsNullOrWhiteSpace(CredentialsTextBox.Text) ? null : CredentialsTextBox.Text.Trim(),
                CreatedAt = DateTime.UtcNow, // ИСПРАВЛЕНО: используем UTC
                ApprovedAt = DateTime.UtcNow // ИСПРАВЛЕНО: используем UTC
            };
        }

        private string GenerateUsername()
        {
            string baseUsername = FullNameTextBox.Text.Trim().ToLower().Replace(" ", ".");
            if (baseUsername.Length > 40) baseUsername = baseUsername.Substring(0, 40);

            string username = baseUsername;
            int counter = 1;

            // Проверяем уникальность username
            while (_context.Users.Any(u => u.Username == username))
            {
                username = $"{baseUsername}{counter}";
                if (username.Length > 50) username = username.Substring(0, 50);
                counter++;
            }

            return username;
        }

        private string GenerateEmail()
        {
            string baseName = FullNameTextBox.Text.Trim().ToLower().Replace(" ", ".");
            if (baseName.Length > 30) baseName = baseName.Substring(0, 30);

            string baseEmail = baseName + "@artgallery.com";
            string email = baseEmail;
            int counter = 1;

            // Проверяем уникальность email
            while (_context.Users.Any(u => u.Email == email))
            {
                email = $"{baseName}{counter}@artgallery.com";
                if (email.Length > 100) email = email.Substring(0, 100);
                counter++;
            }

            return email;
        }

        private string GetFirstNameFromFullName()
        {
            var names = FullNameTextBox.Text.Trim().Split(' ');
            return names.Length > 0 ? names[0] : null;
        }

        private string GetLastNameFromFullName()
        {
            var names = FullNameTextBox.Text.Trim().Split(' ');
            return names.Length > 1 ? string.Join(" ", names.Skip(1)) : null;
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}