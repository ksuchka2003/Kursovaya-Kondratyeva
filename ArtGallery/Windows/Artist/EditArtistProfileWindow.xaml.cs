using ArtGallery.Data;
using ArtGallery.Data.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Win32;
using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using Application = ArtGallery.Data.Application;

namespace ArtGallery.Windows.Artist
{
    public partial class EditArtistProfileWindow : Window
    {
        private readonly ApplicationDbContext _context;
        private ArtGallery.Data.Models.User _currentUser;
        private ArtistProfile _artistProfile;
        private string _newAvatarPath;
        private bool _avatarChanged = false;

        public EditArtistProfileWindow()
        {
            InitializeComponent();
            _context = new ApplicationDbContext();
            Loaded += EditArtistProfileWindow_Loaded;
        }

        private async void EditArtistProfileWindow_Loaded(object sender, RoutedEventArgs e)
        {
            try
            {
                if (Application.CurrentUser == null)
                {
                    MessageBox.Show("Пользователь не авторизован", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                    Close();
                    return;
                }

                // Загружаем полные данные пользователя и профиль художника из базы
                _currentUser = await _context.Users
                    .Include(u => u.ArtistProfile)
                    .FirstOrDefaultAsync(u => u.UserId == Application.CurrentUser.UserId);

                if (_currentUser == null)
                {
                    MessageBox.Show("Пользователь не найден", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                    Close();
                    return;
                }

                _artistProfile = _currentUser.ArtistProfile;

                if (_artistProfile == null)
                {
                    MessageBox.Show("Профиль художника не найден", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                    Close();
                    return;
                }

                LoadArtistData();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки данных: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadArtistData()
        {
            // Заполняем поля данными художника
            FullNameTextBox.Text = _artistProfile.FullName;
            PseudonymTextBox.Text = _artistProfile.Pseudonym;
            BirthYearTextBox.Text = _artistProfile.BirthYear?.ToString();
            DeathYearTextBox.Text = _artistProfile.DeathYear?.ToString();
            NationalityTextBox.Text = _artistProfile.Nationality;
            PaintingStyleTextBox.Text = _artistProfile.PaintingStyle;
            BioTextBox.Text = _artistProfile.Bio;
            EducationTextBox.Text = _artistProfile.Education;
            TechniquesTextBox.Text = _artistProfile.Techniques;

            // Загружаем аватар
            LoadAvatar();
        }

        private void LoadAvatar()
        {
            try
            {
                BitmapImage avatarImage = LoadArtistAvatarImage();
                if (avatarImage != null)
                {
                    AvatarImage.Source = avatarImage;
                }
                else
                {
                    // Если вообще ничего не найдено, можно установить прозрачное изображение
                    AvatarImage.Source = null;
                }
            }
            catch
            {
                AvatarImage.Source = null;
            }
        }

        private string GetImagePath(string imagePath)
        {
            if (string.IsNullOrEmpty(imagePath)) return imagePath;

            if (File.Exists(imagePath)) return imagePath;

            string fileName = Path.GetFileName(imagePath);

            string projectRoot = Directory.GetParent(AppDomain.CurrentDomain.BaseDirectory).Parent.Parent.Parent.FullName;

            string[] possiblePaths =
            {
        Path.Combine(projectRoot, "Pictures", "Artists", fileName),
        Path.Combine(projectRoot, "Pictures", "Avatars", fileName),
        Path.Combine(projectRoot, "Pictures", "Content", fileName),
        Path.Combine("Pictures", "Artists", fileName),
        Path.Combine("Pictures", "Avatars", fileName),
        Path.Combine("Pictures", "Content", fileName),
        @"C:\Users\Владимир\Desktop\Kursovaya Kondratyeva\ArtGallery\Pictures\Artists\" + fileName
    };

            foreach (var path in possiblePaths)
            {
                if (File.Exists(path)) return path;
            }

            return imagePath;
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
                try
                {
                    _newAvatarPath = openFileDialog.FileName;
                    _avatarChanged = true;

                    // Проверяем, что файл существует
                    if (File.Exists(_newAvatarPath))
                    {
                        var bitmap = new BitmapImage();
                        bitmap.BeginInit();
                        bitmap.UriSource = new Uri(_newAvatarPath, UriKind.Absolute);
                        bitmap.CacheOption = BitmapCacheOption.OnLoad;
                        bitmap.EndInit();
                        AvatarImage.Source = bitmap;
                    }
                    else
                    {
                        MessageBox.Show("Выбранный файл не существует", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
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

            // Устанавливаем аватар по умолчанию для художника
            AvatarImage.Source = GetDefaultArtistAvatar();
        }

        private void NumberValidationTextBox(object sender, System.Windows.Input.TextCompositionEventArgs e)
        {
            // Разрешаем только цифры
            e.Handled = !char.IsDigit(e.Text, 0);
        }

        private async void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (!ValidateInput())
                    return;

                if (!await ValidateCurrentPassword())
                    return;

                await UpdateArtistProfile();

                MessageBox.Show("Профиль художника успешно обновлен!", "Успех",
                    MessageBoxButton.OK, MessageBoxImage.Information);

                // Уведомляем об обновлении профиля художника
                Application.RaiseArtistUpdated(_artistProfile.ArtistId);

                DialogResult = true;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка сохранения: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private bool ValidateInput()
        {
            if (string.IsNullOrWhiteSpace(FullNameTextBox.Text))
            {
                MessageBox.Show("Введите полное имя", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return false;
            }

            // Проверяем годы на валидность
            if (!string.IsNullOrEmpty(BirthYearTextBox.Text))
            {
                if (!int.TryParse(BirthYearTextBox.Text, out int birthYear) || birthYear < 1000 || birthYear > DateTime.Now.Year)
                {
                    MessageBox.Show("Введите корректный год рождения", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                    return false;
                }
            }

            if (!string.IsNullOrEmpty(DeathYearTextBox.Text))
            {
                if (!int.TryParse(DeathYearTextBox.Text, out int deathYear) || deathYear < 1000 || deathYear > DateTime.Now.Year)
                {
                    MessageBox.Show("Введите корректный год смерти", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                    return false;
                }

                if (!string.IsNullOrEmpty(BirthYearTextBox.Text) &&
                    int.TryParse(BirthYearTextBox.Text, out int birthYear) &&
                    deathYear <= birthYear)
                {
                    MessageBox.Show("Год смерти должен быть больше года рождения", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                    return false;
                }
            }

            if (string.IsNullOrEmpty(CurrentPasswordBox.Password))
            {
                MessageBox.Show("Введите текущий пароль для подтверждения изменений", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return false;
            }

            return true;
        }

        private async Task<bool> ValidateCurrentPassword()
        {
            // Проверяем текущий пароль с помощью класса Verification
            if (!Verification.VerifyPassword(CurrentPasswordBox.Password, _currentUser.PasswordHash))
            {
                MessageBox.Show("Неверный текущий пароль", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return false;
            }

            return true;
        }

        private async Task UpdateArtistProfile()
        {
            // Обновляем данные профиля художника
            _artistProfile.FullName = FullNameTextBox.Text.Trim();
            _artistProfile.Pseudonym = string.IsNullOrWhiteSpace(PseudonymTextBox.Text) ? null : PseudonymTextBox.Text.Trim();

            if (int.TryParse(BirthYearTextBox.Text, out int birthYear))
                _artistProfile.BirthYear = birthYear;
            else
                _artistProfile.BirthYear = null;

            if (int.TryParse(DeathYearTextBox.Text, out int deathYear))
                _artistProfile.DeathYear = deathYear;
            else
                _artistProfile.DeathYear = null;

            _artistProfile.Nationality = string.IsNullOrWhiteSpace(NationalityTextBox.Text) ? null : NationalityTextBox.Text.Trim();
            _artistProfile.PaintingStyle = string.IsNullOrWhiteSpace(PaintingStyleTextBox.Text) ? null : PaintingStyleTextBox.Text.Trim();
            _artistProfile.Bio = string.IsNullOrWhiteSpace(BioTextBox.Text) ? null : BioTextBox.Text.Trim();
            _artistProfile.Education = string.IsNullOrWhiteSpace(EducationTextBox.Text) ? null : EducationTextBox.Text.Trim();
            _artistProfile.Techniques = string.IsNullOrWhiteSpace(TechniquesTextBox.Text) ? null : TechniquesTextBox.Text.Trim();

            // Обновляем аватар если нужно
            if (_avatarChanged)
            {
                if (_newAvatarPath != null)
                {
                    // Копируем новое изображение в папку аватаров художников
                    _artistProfile.PhotoUrl = await CopyAvatarToFolder(_newAvatarPath);
                }
                else
                {
                    // Устанавливаем путь к аватару по умолчанию для художников
                    string defaultArtistAvatarPath = @"C:\Users\Владимир\Desktop\Kursovaya Kondratyeva\ArtGallery\Pictures\Системки\default_artist.png";
                    if (File.Exists(defaultArtistAvatarPath))
                    {
                        _artistProfile.PhotoUrl = defaultArtistAvatarPath;
                    }
                    else
                    {
                        _artistProfile.PhotoUrl = null;
                    }
                }
            }

            await _context.SaveChangesAsync();
        }

        private async Task<string> CopyAvatarToFolder(string sourcePath)
        {
            try
            {
                string fileName = $"artist_{_artistProfile.ArtistId}_{DateTime.Now:yyyyMMddHHmmss}{Path.GetExtension(sourcePath)}";
                string avatarsFolder = Path.Combine(Directory.GetParent(AppDomain.CurrentDomain.BaseDirectory).Parent.Parent.Parent.FullName, "Pictures", "Artists");

                // Создаем папку, если она не существует
                Directory.CreateDirectory(avatarsFolder);

                string destinationPath = Path.Combine(avatarsFolder, fileName);

                // Копируем файл
                File.Copy(sourcePath, destinationPath, true);

                // Удаляем старый аватар, если он существует
                if (!string.IsNullOrEmpty(_artistProfile.PhotoUrl))
                {
                    string oldImagePath = GetImagePath(_artistProfile.PhotoUrl);
                    if (File.Exists(oldImagePath) && oldImagePath != destinationPath)
                    {
                        try
                        {
                            File.Delete(oldImagePath);
                        }
                        catch
                        {
                            // Игнорируем ошибки удаления старого файла
                        }
                    }
                }

                return destinationPath;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при копировании изображения: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return sourcePath; // Возвращаем исходный путь в случае ошибки
            }
        }


        private BitmapImage LoadArtistAvatarImage()
        {
            try
            {
                if (!string.IsNullOrEmpty(_artistProfile.PhotoUrl))
                {
                    string imagePath = GetImagePath(_artistProfile.PhotoUrl);
                    if (File.Exists(imagePath))
                    {
                        var bitmap = new BitmapImage();
                        bitmap.BeginInit();
                        bitmap.UriSource = new Uri(imagePath, UriKind.Absolute);
                        bitmap.CacheOption = BitmapCacheOption.OnLoad;
                        bitmap.EndInit();
                        return bitmap;
                    }
                }

                // Если фото художника не найдено, возвращаем изображение по умолчанию
                return GetDefaultArtistAvatar();
            }
            catch
            {
                return GetDefaultArtistAvatar();
            }
        }

        private BitmapImage GetDefaultArtistAvatar()
        {
            // Путь к изображению по умолчанию для художников
            string[] defaultPaths =
            {
        Path.Combine("Pictures", "Системки", "default_artist.png"),
        Path.Combine("Pictures", "Системки", "default.png"),
        @"C:\Users\Владимир\Desktop\Kursovaya Kondratyeva\ArtGallery\Pictures\Системки\default_artist.png",
        @"C:\Users\Владимир\Desktop\Kursovaya Kondratyeva\ArtGallery\Pictures\Системки\default.png"
    };

            foreach (var path in defaultPaths)
            {
                if (File.Exists(path))
                {
                    var bitmap = new BitmapImage();
                    bitmap.BeginInit();
                    bitmap.UriSource = new Uri(path, UriKind.Absolute);
                    bitmap.CacheOption = BitmapCacheOption.OnLoad;
                    bitmap.EndInit();
                    return bitmap;
                }
            }

            // Если файл по умолчанию не найден, возвращаем null
            return null;
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}