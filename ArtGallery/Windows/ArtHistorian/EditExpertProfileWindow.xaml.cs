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

namespace ArtGallery.Windows.Expert
{
    public partial class EditExpertProfileWindow : Window
    {
        private readonly ApplicationDbContext _context;
        private ArtGallery.Data.Models.User _currentUser;
        private ExpertProfile _expertProfile;
        private string _newAvatarPath;
        private bool _avatarChanged = false;

        public EditExpertProfileWindow()
        {
            InitializeComponent();
            _context = new ApplicationDbContext();
            Loaded += EditExpertProfileWindow_Loaded;
        }

        private async void EditExpertProfileWindow_Loaded(object sender, RoutedEventArgs e)
        {
            try
            {
                if (Application.CurrentUser == null)
                {
                    MessageBox.Show("Пользователь не авторизован", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                    Close();
                    return;
                }

                // Загружаем полные данные пользователя и профиль искусствоведа из базы
                _currentUser = await _context.Users
                    .Include(u => u.ExpertProfile)
                    .FirstOrDefaultAsync(u => u.UserId == Application.CurrentUser.UserId);

                if (_currentUser == null)
                {
                    MessageBox.Show("Пользователь не найден", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                    Close();
                    return;
                }

                _expertProfile = _currentUser.ExpertProfile;

                if (_expertProfile == null)
                {
                    MessageBox.Show("Профиль искусствоведа не найден", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                    Close();
                    return;
                }

                LoadExpertData();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки данных: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadExpertData()
        {
            // Заполняем поля данными искусствоведа
            FullNameTextBox.Text = _expertProfile.FullName;
            SpecializationTextBox.Text = _expertProfile.Specialization;
            ExperienceYearsTextBox.Text = _expertProfile.ExperienceYears?.ToString();
            StatusTextBox.Text = _expertProfile.Status;
            BioTextBox.Text = _expertProfile.Bio;
            EducationTextBox.Text = _expertProfile.Education;
            CredentialsTextBox.Text = _expertProfile.Credentials;

            // Загружаем аватар
            LoadAvatar();
        }

        private void LoadAvatar()
        {
            try
            {
                BitmapImage avatarImage = LoadExpertAvatarImage();
                if (avatarImage != null)
                {
                    AvatarImage.Source = avatarImage;
                }
                else
                {
                    AvatarImage.Source = null;
                }
            }
            catch
            {
                AvatarImage.Source = null;
            }
        }

        private BitmapImage LoadExpertAvatarImage()
        {
            try
            {
                if (!string.IsNullOrEmpty(_expertProfile.PhotoUrl))
                {
                    string imagePath = GetImagePath(_expertProfile.PhotoUrl);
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

                // Если фото искусствоведа не найдено, возвращаем изображение по умолчанию
                return GetDefaultExpertAvatar();
            }
            catch
            {
                return GetDefaultExpertAvatar();
            }
        }

        private BitmapImage GetDefaultExpertAvatar()
        {
            string[] defaultPaths =
            {
                Path.Combine("Pictures", "Системки", "default_expert.png"),
                Path.Combine("Pictures", "Системки", "default_avatar.png"),
                Path.Combine("Pictures", "Системки", "default.png"),
                @"C:\Users\kseni\Desktop\Kursovaya\ArtGallery\Pictures\Системки\default_expert.png"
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

            return null;
        }

        private string GetImagePath(string imagePath)
        {
            if (string.IsNullOrEmpty(imagePath)) return imagePath;

            if (File.Exists(imagePath)) return imagePath;

            string fileName = Path.GetFileName(imagePath);

            string projectRoot = Directory.GetParent(AppDomain.CurrentDomain.BaseDirectory).Parent.Parent.Parent.FullName;

            string[] possiblePaths =
            {
                Path.Combine(projectRoot, "Pictures", "Experts", fileName),
                Path.Combine(projectRoot, "Pictures", "Avatars", fileName),
                Path.Combine(projectRoot, "Pictures", "Content", fileName),
                Path.Combine("Pictures", "Experts", fileName),
                Path.Combine("Pictures", "Avatars", fileName),
                Path.Combine("Pictures", "Content", fileName),
                @"C:\Users\kseni\Desktop\Kursovaya\ArtGallery\Pictures\Experts\" + fileName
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
            AvatarImage.Source = GetDefaultExpertAvatar();
        }

        private void NumberValidationTextBox(object sender, System.Windows.Input.TextCompositionEventArgs e)
        {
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

                await UpdateExpertProfile();

                MessageBox.Show("Профиль искусствоведа успешно обновлен!", "Успех",
                    MessageBoxButton.OK, MessageBoxImage.Information);

                Application.RaiseExpertUpdated(_expertProfile.ExpertId);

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

            if (!string.IsNullOrEmpty(ExperienceYearsTextBox.Text))
            {
                if (!int.TryParse(ExperienceYearsTextBox.Text, out int experience) || experience < 0 || experience > 100)
                {
                    MessageBox.Show("Введите корректное количество лет опыта", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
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
            if (!Verification.VerifyPassword(CurrentPasswordBox.Password, _currentUser.PasswordHash))
            {
                MessageBox.Show("Неверный текущий пароль", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return false;
            }

            return true;
        }

        private async Task UpdateExpertProfile()
        {
            _expertProfile.FullName = FullNameTextBox.Text.Trim();
            _expertProfile.Specialization = string.IsNullOrWhiteSpace(SpecializationTextBox.Text) ? null : SpecializationTextBox.Text.Trim();

            if (int.TryParse(ExperienceYearsTextBox.Text, out int experience))
                _expertProfile.ExperienceYears = experience;
            else
                _expertProfile.ExperienceYears = null;

            _expertProfile.Status = string.IsNullOrWhiteSpace(StatusTextBox.Text) ? null : StatusTextBox.Text.Trim();
            _expertProfile.Bio = string.IsNullOrWhiteSpace(BioTextBox.Text) ? null : BioTextBox.Text.Trim();
            _expertProfile.Education = string.IsNullOrWhiteSpace(EducationTextBox.Text) ? null : EducationTextBox.Text.Trim();
            _expertProfile.Credentials = string.IsNullOrWhiteSpace(CredentialsTextBox.Text) ? null : CredentialsTextBox.Text.Trim();

            if (_avatarChanged)
            {
                if (_newAvatarPath != null)
                {
                    _expertProfile.PhotoUrl = await CopyAvatarToFolder(_newAvatarPath);
                }
                else
                {
                    string defaultExpertAvatarPath = @"C:\Users\kseni\Desktop\Kursovaya\ArtGallery\Pictures\Системки\default_expert.png";
                    if (File.Exists(defaultExpertAvatarPath))
                    {
                        _expertProfile.PhotoUrl = defaultExpertAvatarPath;
                    }
                    else
                    {
                        _expertProfile.PhotoUrl = null;
                    }
                }
            }

            await _context.SaveChangesAsync();
        }

        private async Task<string> CopyAvatarToFolder(string sourcePath)
        {
            try
            {
                string fileName = $"expert_{_expertProfile.ExpertId}_{DateTime.Now:yyyyMMddHHmmss}{Path.GetExtension(sourcePath)}";
                string avatarsFolder = Path.Combine(Directory.GetParent(AppDomain.CurrentDomain.BaseDirectory).Parent.Parent.Parent.FullName, "Pictures", "Experts");

                Directory.CreateDirectory(avatarsFolder);

                string destinationPath = Path.Combine(avatarsFolder, fileName);

                File.Copy(sourcePath, destinationPath, true);

                if (!string.IsNullOrEmpty(_expertProfile.PhotoUrl))
                {
                    string oldImagePath = GetImagePath(_expertProfile.PhotoUrl);
                    if (File.Exists(oldImagePath) && oldImagePath != destinationPath)
                    {
                        try
                        {
                            File.Delete(oldImagePath);
                        }
                        catch
                        {
                            // Игнорируем ошибки удаления
                        }
                    }
                }

                return destinationPath;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при копировании изображения: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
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