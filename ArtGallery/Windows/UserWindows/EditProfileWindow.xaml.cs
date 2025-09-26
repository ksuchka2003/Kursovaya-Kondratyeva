using ArtGallery.Data;
using ArtGallery.Data.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Win32;
using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using Application = ArtGallery.Data.Application;

namespace ArtGallery.Windows.User
{
    public partial class EditProfileWindow : Window
    {
        private readonly ApplicationDbContext _context;
        private ArtGallery.Data.Models.User _currentUser;
        private string _newAvatarPath;
        private bool _avatarChanged = false;

        public EditProfileWindow()
        {
            InitializeComponent();
            _context = new ApplicationDbContext();
            Loaded += EditProfileWindow_Loaded;
        }

        private async void EditProfileWindow_Loaded(object sender, RoutedEventArgs e)
        {
            try
            {
                if (Application.CurrentUser == null)
                {
                    MessageBox.Show("Пользователь не авторизован", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                    Close();
                    return;
                }

                // Загружаем полные данные пользователя из базы
                _currentUser = await _context.Users
                    .FirstOrDefaultAsync(u => u.UserId == Application.CurrentUser.UserId);

                if (_currentUser == null)
                {
                    MessageBox.Show("Пользователь не найден", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                    Close();
                    return;
                }

                LoadUserData();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки данных: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadUserData()
        {
            // Заполняем поля данными пользователя
            FirstNameTextBox.Text = _currentUser.FirstName;
            LastNameTextBox.Text = _currentUser.LastName;
            UsernameTextBox.Text = _currentUser.Username;
            EmailTextBox.Text = _currentUser.Email;
            PaymentCredentialsTextBox.Text = _currentUser.PaymentCredentials;

            // Загружаем аватар
            LoadAvatar();
        }

        private void LoadAvatar()
        {
            try
            {
                if (!string.IsNullOrEmpty(_currentUser.PhotoUrl) && File.Exists(_currentUser.PhotoUrl))
                {
                    var bitmap = new BitmapImage();
                    bitmap.BeginInit();
                    bitmap.UriSource = new Uri(_currentUser.PhotoUrl, UriKind.Absolute);
                    bitmap.CacheOption = BitmapCacheOption.OnLoad;
                    bitmap.EndInit();
                    AvatarImage.Source = bitmap;
                }
                else
                {
                    // Устанавливаем аватар по умолчанию
                    AvatarImage.Source = Application.CurrentUserAvatar;
                }
            }
            catch
            {
                AvatarImage.Source = Application.CurrentUserAvatar;
            }
        }

        private void ChangePhotoButton_Click(object sender, RoutedEventArgs e)
        {
            var openFileDialog = new OpenFileDialog
            {
                Filter = "Image Files|*.jpg;*.jpeg;*.png;*.bmp|All Files|*.*",
                Title = "Выберите новое фото профиля"
            };

            if (openFileDialog.ShowDialog() == true)
            {
                _newAvatarPath = openFileDialog.FileName;
                _avatarChanged = true;

                // Показываем превью нового аватара
                try
                {
                    var bitmap = new BitmapImage();
                    bitmap.BeginInit();
                    bitmap.UriSource = new Uri(_newAvatarPath, UriKind.Absolute);
                    bitmap.CacheOption = BitmapCacheOption.OnLoad;
                    bitmap.EndInit();
                    AvatarImage.Source = bitmap;
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка загрузки изображения: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void RemovePhotoButton_Click(object sender, RoutedEventArgs e)
        {
            _avatarChanged = true;
            _newAvatarPath = null;

            // Устанавливаем аватар по умолчанию
            AvatarImage.Source = Application.CurrentUserAvatar;
        }

        private async void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (!ValidateInput())
                    return;

                // Проверяем текущий пароль если меняются важные данные
                if (!await ValidateCurrentPassword())
                    return;

                // Обновляем данные пользователя
                await UpdateUserProfile();

                MessageBox.Show("Профиль успешно обновлен!", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);

                DialogResult = true;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка сохранения: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private bool ValidateInput()
        {
            if (string.IsNullOrWhiteSpace(UsernameTextBox.Text))
            {
                MessageBox.Show("Введите имя пользователя", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return false;
            }

            if (string.IsNullOrWhiteSpace(EmailTextBox.Text))
            {
                MessageBox.Show("Введите email", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return false;
            }

            // Проверяем уникальность username и email
            var existingUser = _context.Users
                .FirstOrDefault(u => u.Username == UsernameTextBox.Text && u.UserId != _currentUser.UserId);

            if (existingUser != null)
            {
                MessageBox.Show("Это имя пользователя уже занято", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return false;
            }

            var existingEmail = _context.Users
                .FirstOrDefault(u => u.Email == EmailTextBox.Text && u.UserId != _currentUser.UserId);

            if (existingEmail != null)
            {
                MessageBox.Show("Этот email уже используется", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return false;
            }

            // Проверяем совпадение новых паролей
            if (!string.IsNullOrEmpty(NewPasswordBox.Password) || !string.IsNullOrEmpty(ConfirmPasswordBox.Password))
            {
                if (NewPasswordBox.Password != ConfirmPasswordBox.Password)
                {
                    MessageBox.Show("Новые пароли не совпадают", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                    return false;
                }

                if (NewPasswordBox.Password.Length < 6)
                {
                    MessageBox.Show("Пароль должен содержать минимум 6 символов", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                    return false;
                }
            }

            return true;
        }

        private async Task<bool> ValidateCurrentPassword()
        {
            // Если меняется пароль или email, требуем текущий пароль
            if (!string.IsNullOrEmpty(NewPasswordBox.Password) ||
                EmailTextBox.Text != _currentUser.Email ||
                !string.IsNullOrEmpty(CurrentPasswordBox.Password))
            {
                if (string.IsNullOrEmpty(CurrentPasswordBox.Password))
                {
                    MessageBox.Show("Введите текущий пароль для подтверждения изменений", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                    return false;
                }

                // Проверяем текущий пароль с помощью класса Verification
                if (!Verification.VerifyPassword(CurrentPasswordBox.Password, _currentUser.PasswordHash))
                {
                    MessageBox.Show("Неверный текущий пароль", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                    return false;
                }
            }

            return true;
        }

        private async Task UpdateUserProfile()
        {
            // Обновляем основные данные
            _currentUser.FirstName = string.IsNullOrWhiteSpace(FirstNameTextBox.Text) ? null : FirstNameTextBox.Text.Trim();
            _currentUser.LastName = string.IsNullOrWhiteSpace(LastNameTextBox.Text) ? null : LastNameTextBox.Text.Trim();
            _currentUser.Username = UsernameTextBox.Text.Trim();
            _currentUser.Email = EmailTextBox.Text.Trim();
            _currentUser.PaymentCredentials = string.IsNullOrWhiteSpace(PaymentCredentialsTextBox.Text) ? null : PaymentCredentialsTextBox.Text.Trim();

            // Обновляем пароль если нужно
            if (!string.IsNullOrEmpty(NewPasswordBox.Password))
            {
                _currentUser.PasswordHash = Verification.HashPassword(NewPasswordBox.Password);
            }

            // Обновляем аватар если нужно
            if (_avatarChanged)
            {
                if (_newAvatarPath != null)
                {
                    // Копируем новое изображение в папку аватаров
                    _currentUser.PhotoUrl = await CopyAvatarToFolder(_newAvatarPath);
                }
                else
                {
                    // Устанавливаем аватар по умолчанию
                    _currentUser.PhotoUrl = Application.GetDefaultAvatarPath();
                }
            }

            await _context.SaveChangesAsync();

            // Обновляем данные в приложении
            Application.UpdateCurrentUser(_currentUser);
            Application.RaiseUserUpdated(); // Уведомляем об обновлении
        }

        private async Task<string> CopyAvatarToFolder(string sourcePath)
        {
            try
            {
                string fileName = $"avatar_{_currentUser.UserId}_{DateTime.Now:yyyyMMddHHmmss}{Path.GetExtension(sourcePath)}";
                string avatarsFolder = Path.Combine(Directory.GetParent(AppDomain.CurrentDomain.BaseDirectory).Parent.Parent.Parent.FullName, "Pictures", "Avatars");

                Directory.CreateDirectory(avatarsFolder);

                string destinationPath = Path.Combine(avatarsFolder, fileName);

                File.Copy(sourcePath, destinationPath);

                // Удаляем старый аватар если он не дефолтный
                if (!string.IsNullOrEmpty(_currentUser.PhotoUrl) &&
                    !_currentUser.PhotoUrl.Contains("emptyAvatar") &&
                    File.Exists(_currentUser.PhotoUrl))
                {
                    try
                    {
                        File.Delete(_currentUser.PhotoUrl);
                    }
                    catch
                    {
                        // Игнорируем ошибки удаления старого файла
                    }
                }

                return destinationPath;
            }
            catch (Exception ex)
            {
                // Если не удалось скопировать, используем оригинальный путь
                return sourcePath;
            }
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}