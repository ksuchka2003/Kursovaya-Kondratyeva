using ArtGallery.Data;
using ArtGallery.Data.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using Application = ArtGallery.Data.Application;

namespace ArtGallery.Windows
{
    public partial class AddExhibitionWindow : Window
    {
        private readonly ApplicationDbContext _context;
        private readonly bool _isEditing;
        private readonly int _editingExhibitionId;
        private Exhibition _editingExhibition;
        private ObservableCollection<Artwork> _selectedArtworks;
        private BitmapImage _coverPreview;

        public AddExhibitionWindow(bool isEditing = false, int exhibitionId = 0)
        {
            InitializeComponent();
            _context = new ApplicationDbContext();
            _isEditing = isEditing;
            _editingExhibitionId = exhibitionId;
            _selectedArtworks = new ObservableCollection<Artwork>();
            Loaded += AddExhibitionWindow_Loaded;
        }

        private void UpdateWindowTitle()
        {
            Title = _isEditing ? "Редактирование выставки" : "Создать выставку";
            WindowTitleText.Text = _isEditing ? "РЕДАКТИРОВАНИЕ ВЫСТАВКИ" : "СОЗДАНИЕ ВЫСТАВКИ";
        }

        private void UpdateActionButtons()
        {
            if (_isEditing)
            {
                SaveButton.Content = "Сохранить изменения";

                var deleteButton = new Button
                {
                    Content = "🗑️ Удалить выставку",
                    Background = System.Windows.Media.Brushes.DarkRed,
                    Margin = new Thickness(0, 0, 10, 0),
                    FontWeight = FontWeights.Bold
                };
                deleteButton.Click += DeleteButton_Click;

                ButtonsPanel.Children.Insert(0, deleteButton);
            }
        }

        private async void AddExhibitionWindow_Loaded(object sender, RoutedEventArgs e)
        {
            try
            {
                UpdateWindowTitle();
                CheckUserExpertProfile();

                if (_isEditing)
                {
                    await LoadExhibitionData();
                    UpdateActionButtons();
                }
                else
                {
                    // Устанавливаем даты по умолчанию для новой выставки
                    StartDatePicker.SelectedDate = DateTime.Today;
                    EndDatePicker.SelectedDate = DateTime.Today.AddMonths(1);
                }

                SelectedArtworksItemsControl.ItemsSource = _selectedArtworks;
                UpdateArtworksCount();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки данных: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async Task LoadExhibitionData()
        {
            _editingExhibition = await _context.Exhibitions
                .Include(e => e.ExhibitionArtworks)
                    .ThenInclude(ea => ea.Artwork)
                        .ThenInclude(a => a.Artist)
                .FirstOrDefaultAsync(e => e.ExhibitionId == _editingExhibitionId);

            if (_editingExhibition == null)
            {
                MessageBox.Show("Выставка не найдена", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                Close();
                return;
            }

            // Заполняем поля данными
            TitleTextBox.Text = _editingExhibition.Title;
            ShortDescriptionTextBox.Text = _editingExhibition.ShortDescription;
            DescriptionTextBox.Text = _editingExhibition.Description;
            StartDatePicker.SelectedDate = _editingExhibition.StartDate.ToDateTime(TimeOnly.MinValue);
            EndDatePicker.SelectedDate = _editingExhibition.EndDate.ToDateTime(TimeOnly.MinValue);
            LocationTextBox.Text = _editingExhibition.Location;
            IsVirtualCheckBox.IsChecked = _editingExhibition.IsVirtual;
            TicketPriceTextBox.Text = _editingExhibition.TicketPrice?.ToString();
            MaxVisitorsTextBox.Text = _editingExhibition.MaxVisitors?.ToString();
            IsPublishedCheckBox.IsChecked = _editingExhibition.IsPublished;
            CoverImagePathTextBox.Text = _editingExhibition.CoverImageUrl;

            // Загружаем выбранные картины
            foreach (var exhibitionArtwork in _editingExhibition.ExhibitionArtworks)
            {
                if (exhibitionArtwork.Artwork != null)
                {
                    _selectedArtworks.Add(exhibitionArtwork.Artwork);
                }
            }

            // Загружаем превью обложки
            LoadCoverPreview(_editingExhibition.CoverImageUrl);
        }

        private void CheckUserExpertProfile()
        {
            if (Application.CurrentUser == null)
            {
                MessageBox.Show("Для создания выставок необходимо быть авторизованным искусствоведом", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                Close();
                return;
            }

            var expertProfile = _context.ExpertProfiles
                .FirstOrDefault(e => e.UserId == Application.CurrentUser.UserId);

            if (expertProfile == null)
            {
                MessageBox.Show("У вас нет профиля искусствоведа. Создайте профиль искусствоведа сначала.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                Close();
            }
        }

        private void SelectCoverImageButton_Click(object sender, RoutedEventArgs e)
        {
            var openFileDialog = new OpenFileDialog
            {
                Filter = "Image Files|*.jpg;*.jpeg;*.png;*.bmp|All Files|*.*",
                Title = "Выберите изображение обложки"
            };

            if (openFileDialog.ShowDialog() == true)
            {
                CoverImagePathTextBox.Text = openFileDialog.FileName;
                LoadCoverPreview(openFileDialog.FileName);
            }
        }

        private void LoadCoverPreview(string imagePath)
        {
            try
            {
                if (File.Exists(imagePath))
                {
                    _coverPreview = new BitmapImage();
                    _coverPreview.BeginInit();
                    _coverPreview.UriSource = new Uri(imagePath, UriKind.Absolute);
                    _coverPreview.CacheOption = BitmapCacheOption.OnLoad;
                    _coverPreview.EndInit();
                    CoverPreviewImage.Source = _coverPreview;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки изображения: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async void AddArtworksButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var selectArtworksWindow = new SelectArtworksWindow(_selectedArtworks.ToList());
                if (selectArtworksWindow.ShowDialog() == true)
                {
                    _selectedArtworks.Clear();
                    foreach (var artwork in selectArtworksWindow.SelectedArtworks)
                    {
                        _selectedArtworks.Add(artwork);
                    }
                    UpdateArtworksCount();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка выбора картин: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void RemoveArtworkButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.Tag is int artworkId)
            {
                var artworkToRemove = _selectedArtworks.FirstOrDefault(a => a.ArtworkId == artworkId);
                if (artworkToRemove != null)
                {
                    _selectedArtworks.Remove(artworkToRemove);
                    UpdateArtworksCount();
                }
            }
        }

        private void UpdateArtworksCount()
        {
            SelectedArtworksCountText.Text = $"Выбрано картин: {_selectedArtworks.Count}";
            NoArtworksText.Visibility = _selectedArtworks.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        }

        private void ArtworkThumbnail_Loaded(object sender, RoutedEventArgs e)
        {
            if (sender is Image image && image.DataContext is Artwork artwork)
            {
                SetImageSource(image, artwork.ImageUrl, true);
            }
        }

        private void SetImageSource(System.Windows.Controls.Image image, string imagePath, bool isThumbnail = false)
        {
            try
            {
                if (string.IsNullOrEmpty(imagePath))
                {
                    SetDefaultImage(image, isThumbnail);
                    return;
                }

                string fullPath = GetImagePath(imagePath);

                if (File.Exists(fullPath))
                {
                    var bitmap = new BitmapImage();
                    bitmap.BeginInit();
                    bitmap.UriSource = new Uri(fullPath, UriKind.Absolute);
                    bitmap.CacheOption = BitmapCacheOption.OnLoad;

                    if (isThumbnail)
                    {
                        bitmap.DecodePixelWidth = 80;
                    }

                    bitmap.EndInit();
                    image.Source = bitmap;
                }
                else
                {
                    SetDefaultImage(image, isThumbnail);
                }
            }
            catch
            {
                SetDefaultImage(image, isThumbnail);
            }
        }

        private string GetImagePath(string imagePath)
        {
            string fileName = Path.GetFileName(imagePath);

            if (File.Exists(imagePath))
                return imagePath;

            string projectRoot = Directory.GetParent(AppDomain.CurrentDomain.BaseDirectory).Parent.Parent.Parent.FullName;

            string[] possiblePaths =
            {
                Path.Combine(projectRoot, "Pictures", "Exhibitions", fileName),
                Path.Combine(projectRoot, "Pictures", "Content", fileName),
                Path.Combine(projectRoot, "Pictures", "Avatars", fileName),
                Path.Combine("Pictures", "Exhibitions", fileName),
                Path.Combine("Pictures", "Content", fileName),
                @"C:\Users\kseni\Desktop\Kursovaya\ArtGallery\Pictures\Exhibitions\" + fileName,
                @"C:\Users\kseni\Desktop\Kursovaya\ArtGallery\Pictures\Content\" + fileName
            };

            foreach (var path in possiblePaths)
            {
                if (File.Exists(path))
                    return path;
            }

            return imagePath;
        }

        private void SetDefaultImage(Image image, bool isThumbnail = false)
        {
            try
            {
                string defaultImageName = isThumbnail ? "default_thumb.png" : "default.png";

                string[] defaultPaths =
                {
                    Path.Combine("Pictures", "Системки", defaultImageName),
                    Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Pictures", "Системки", defaultImageName),
                    @"C:\Users\kseni\Desktop\Kursovaya\ArtGallery\Pictures\Системки\" + defaultImageName,
                    Path.Combine("Pictures", "Системки", "default.png"), // fallback
                    @"C:\Users\kseni\Desktop\Kursovaya\ArtGallery\Pictures\Системки\default.png"
                };

                foreach (var path in defaultPaths)
                {
                    if (File.Exists(path))
                    {
                        var bitmap = new BitmapImage();
                        bitmap.BeginInit();
                        bitmap.UriSource = new Uri(path, UriKind.Absolute);
                        bitmap.CacheOption = BitmapCacheOption.OnLoad;

                        if (isThumbnail)
                        {
                            bitmap.DecodePixelWidth = 80;
                        }

                        bitmap.EndInit();
                        image.Source = bitmap;
                        return;
                    }
                }

                image.Source = null;
            }
            catch
            {
                image.Source = null;
            }
        }

        private async void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (!ValidateInput())
                    return;

                await SaveExhibition();

                string message = _isEditing ? "Выставка успешно обновлена!" : "Выставка успешно создана!";
                MessageBox.Show(message, "Успех", MessageBoxButton.OK, MessageBoxImage.Information);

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
            if (string.IsNullOrWhiteSpace(TitleTextBox.Text))
            {
                MessageBox.Show("Введите название выставки", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return false;
            }

            if (StartDatePicker.SelectedDate == null)
            {
                MessageBox.Show("Выберите дату начала выставки", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return false;
            }

            if (EndDatePicker.SelectedDate == null)
            {
                MessageBox.Show("Выберите дату окончания выставки", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return false;
            }

            if (StartDatePicker.SelectedDate > EndDatePicker.SelectedDate)
            {
                MessageBox.Show("Дата начала не может быть позже даты окончания", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return false;
            }

            if (_selectedArtworks.Count == 0)
            {
                MessageBox.Show("Добавьте хотя бы одну картину в выставку", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return false;
            }

            return true;
        }

        private async Task SaveExhibition()
        {
            var expertProfile = _context.ExpertProfiles
                .FirstOrDefault(e => e.UserId == Application.CurrentUser.UserId);

            if (expertProfile == null)
                throw new Exception("Профиль искусствоведа не найден");

            string coverImagePath = CoverImagePathTextBox.Text;

            // Копируем изображение только если путь изменился или это новая выставка
            if (!_isEditing || (_editingExhibition != null && coverImagePath != _editingExhibition.CoverImageUrl))
            {
                coverImagePath = await CopyImageToExhibitionsFolder(coverImagePath);
            }

            if (_isEditing && _editingExhibition != null)
            {
                // Редактирование существующей выставки
                _editingExhibition.Title = TitleTextBox.Text.Trim();
                _editingExhibition.ShortDescription = string.IsNullOrWhiteSpace(ShortDescriptionTextBox.Text) ? null : ShortDescriptionTextBox.Text.Trim();
                _editingExhibition.Description = string.IsNullOrWhiteSpace(DescriptionTextBox.Text) ? null : DescriptionTextBox.Text.Trim();
                _editingExhibition.StartDate = DateOnly.FromDateTime(StartDatePicker.SelectedDate.Value);
                _editingExhibition.EndDate = DateOnly.FromDateTime(EndDatePicker.SelectedDate.Value);
                _editingExhibition.Location = string.IsNullOrWhiteSpace(LocationTextBox.Text) ? null : LocationTextBox.Text.Trim();
                _editingExhibition.IsVirtual = IsVirtualCheckBox.IsChecked;
                _editingExhibition.TicketPrice = decimal.TryParse(TicketPriceTextBox.Text, out decimal ticketPrice) ? ticketPrice : null;
                _editingExhibition.MaxVisitors = int.TryParse(MaxVisitorsTextBox.Text, out int maxVisitors) ? maxVisitors : null;
                _editingExhibition.IsPublished = IsPublishedCheckBox.IsChecked;
                _editingExhibition.CoverImageUrl = coverImagePath;
                _editingExhibition.UpdatedAt = DateTime.UtcNow;

                // Обновляем список картин
                await UpdateExhibitionArtworks();
            }
            else
            {
                // Создание новой выставки
                var exhibition = new Exhibition
                {
                    ExpertId = expertProfile.ExpertId,
                    Title = TitleTextBox.Text.Trim(),
                    ShortDescription = string.IsNullOrWhiteSpace(ShortDescriptionTextBox.Text) ? null : ShortDescriptionTextBox.Text.Trim(),
                    Description = string.IsNullOrWhiteSpace(DescriptionTextBox.Text) ? null : DescriptionTextBox.Text.Trim(),
                    StartDate = DateOnly.FromDateTime(StartDatePicker.SelectedDate.Value),
                    EndDate = DateOnly.FromDateTime(EndDatePicker.SelectedDate.Value),
                    Location = string.IsNullOrWhiteSpace(LocationTextBox.Text) ? null : LocationTextBox.Text.Trim(),
                    IsVirtual = IsVirtualCheckBox.IsChecked,
                    TicketPrice = decimal.TryParse(TicketPriceTextBox.Text, out decimal ticketPrice) ? ticketPrice : null,
                    MaxVisitors = int.TryParse(MaxVisitorsTextBox.Text, out int maxVisitors) ? maxVisitors : null,
                    IsPublished = IsPublishedCheckBox.IsChecked,
                    CoverImageUrl = coverImagePath,
                    CreatedAt = DateTime.UtcNow
                };

                _context.Exhibitions.Add(exhibition);
                await _context.SaveChangesAsync();

                // Добавляем картины после сохранения выставки (чтобы получить ExhibitionId)
                await AddExhibitionArtworks(exhibition.ExhibitionId);
            }
        }

        private async Task UpdateExhibitionArtworks()
        {
            // Удаляем старые связи
            var existingArtworks = _context.ExhibitionArtworks
                .Where(ea => ea.ExhibitionId == _editingExhibition.ExhibitionId)
                .ToList();

            _context.ExhibitionArtworks.RemoveRange(existingArtworks);

            // Добавляем новые связи
            await AddExhibitionArtworks(_editingExhibition.ExhibitionId);
        }

        private async Task AddExhibitionArtworks(int exhibitionId)
        {
            foreach (var artwork in _selectedArtworks)
            {
                var exhibitionArtwork = new ExhibitionArtwork
                {
                    ExhibitionId = exhibitionId,
                    ArtworkId = artwork.ArtworkId,
                    AddedByExpertId = _context.ExpertProfiles
                        .First(e => e.UserId == Application.CurrentUser.UserId).ExpertId,
                    AddedAt = DateTime.UtcNow,
                    Status = "approved"
                };
                _context.ExhibitionArtworks.Add(exhibitionArtwork);
            }

            await _context.SaveChangesAsync();
        }

        private async Task<string> CopyImageToExhibitionsFolder(string sourcePath)
        {
            try
            {
                if (string.IsNullOrEmpty(sourcePath) || !File.Exists(sourcePath))
                    return sourcePath;

                string fileName = Path.GetFileName(sourcePath);
                string exhibitionsFolder = Path.Combine(Directory.GetParent(AppDomain.CurrentDomain.BaseDirectory).Parent.Parent.Parent.FullName, "Pictures", "Exhibitions");

                Directory.CreateDirectory(exhibitionsFolder);

                string destinationPath = Path.Combine(exhibitionsFolder, fileName);

                if (File.Exists(destinationPath))
                {
                    string timestamp = DateTime.Now.ToString("yyyyMMddHHmmss");
                    string newFileName = $"{Path.GetFileNameWithoutExtension(fileName)}_{timestamp}{Path.GetExtension(fileName)}";
                    destinationPath = Path.Combine(exhibitionsFolder, newFileName);
                }

                File.Copy(sourcePath, destinationPath);
                return destinationPath;
            }
            catch (Exception ex)
            {
                return sourcePath;
            }
        }

        private async void DeleteButton_Click(object sender, RoutedEventArgs e)
        {
            var result = MessageBox.Show("Вы уверены, что хотите удалить эту выставку? Это действие нельзя отменить.",
                "Подтверждение удаления", MessageBoxButton.YesNo, MessageBoxImage.Warning);

            if (result == MessageBoxResult.Yes)
            {
                try
                {
                    if (_editingExhibition != null)
                    {
                        // Сначала удаляем связанные записи
                        var exhibitionArtworks = _context.ExhibitionArtworks
                            .Where(ea => ea.ExhibitionId == _editingExhibition.ExhibitionId)
                            .ToList();

                        _context.ExhibitionArtworks.RemoveRange(exhibitionArtworks);
                        _context.Exhibitions.Remove(_editingExhibition);

                        await _context.SaveChangesAsync();

                        MessageBox.Show("Выставка успешно удалена", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                        DialogResult = true;
                        Close();
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка удаления: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}