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
using Style = ArtGallery.Data.Models.Style;

namespace ArtGallery.Windows
{
    public partial class AddArtworkWindow : Window
    {
        private readonly ApplicationDbContext _context;
        private BitmapImage _imagePreview;
        private readonly bool _isEditing;
        private readonly int _editingArtworkId;
        private Artwork _editingArtwork;

        public AddArtworkWindow(bool isEditing = false, int artworkId = 0)
        {
            InitializeComponent();
            _context = new ApplicationDbContext();
            _isEditing = isEditing;
            _editingArtworkId = artworkId;
            Loaded += AddArtworkWindow_Loaded;
        }

        private void UpdateWindowTitle()
        {
            Title = _isEditing ? "Редактирование картины" : "Добавить новую картину";
        }

        private void UpdateActionButtons()
        {
            if (_isEditing)
            {
                SaveButton.Content = "Сохранить изменения";

                // Добавляем кнопку удаления
                var deleteButton = new Button
                {
                    Content = "🗑️ Удалить картину",
                    //Style = (System.Windows.Style)FindResource("Button"),
                    Background = System.Windows.Media.Brushes.DarkRed,
                    Margin = new Thickness(0, 0, 10, 0),
                    //Padding = new Thickness(20, 8),
                    FontWeight = FontWeights.Bold
                };
                deleteButton.Click += DeleteButton_Click;

                ButtonsPanel.Children.Insert(0, deleteButton);
            }
        }

        private async void AddArtworkWindow_Loaded(object sender, RoutedEventArgs e)
        {
            try
            {
                UpdateWindowTitle();
                await LoadComboBoxData();
                CheckUserArtistProfile();

                if (_isEditing)
                {
                    await LoadArtworkData();
                    UpdateActionButtons();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки данных: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async Task LoadComboBoxData()
        {
            var styles = await _context.Styles.ToListAsync();
            var genres = await _context.Genres.ToListAsync();
            var techniques = await _context.Techniques.ToListAsync();

            StyleComboBox.ItemsSource = styles;
            GenreComboBox.ItemsSource = genres;
            TechniqueComboBox.ItemsSource = techniques;

            // Устанавливаем SelectedValuePath для привязки
            StyleComboBox.SelectedValuePath = "StyleId";
            GenreComboBox.SelectedValuePath = "GenreId";
            TechniqueComboBox.SelectedValuePath = "TechniqueId";
        }

        private async Task LoadArtworkData()
        {
            _editingArtwork = await _context.Artworks
                .Include(a => a.Style)
                .Include(a => a.Genre)
                .Include(a => a.Technique)
                .FirstOrDefaultAsync(a => a.ArtworkId == _editingArtworkId);

            if (_editingArtwork == null)
            {
                MessageBox.Show("Картина не найдена", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                Close();
                return;
            }

            // Заполняем поля данными
            TitleTextBox.Text = _editingArtwork.Title;
            DescriptionTextBox.Text = _editingArtwork.Description;
            YearTextBox.Text = _editingArtwork.CreationYear?.ToString();
            WidthTextBox.Text = _editingArtwork.WidthCm?.ToString();
            HeightTextBox.Text = _editingArtwork.HeightCm?.ToString();
            ColorPaletteTextBox.Text = _editingArtwork.ColorPalette;
            ImagePathTextBox.Text = _editingArtwork.ImageUrl;
            PriceTextBox.Text = _editingArtwork.Price?.ToString();
            IsForSaleCheckBox.IsChecked = _editingArtwork.IsForSale;

            // Устанавливаем выбранные значения в комбобоксы
            if (_editingArtwork.StyleId.HasValue)
                StyleComboBox.SelectedValue = _editingArtwork.StyleId;
            if (_editingArtwork.GenreId.HasValue)
                GenreComboBox.SelectedValue = _editingArtwork.GenreId;
            if (_editingArtwork.TechniqueId.HasValue)
                TechniqueComboBox.SelectedValue = _editingArtwork.TechniqueId;

            // Загружаем превью изображения
            LoadImagePreview(_editingArtwork.ImageUrl);
        }

        private void CheckUserArtistProfile()
        {
            if (Application.CurrentUser == null)
            {
                MessageBox.Show("Для работы с картинами необходимо быть авторизованным художником", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                Close();
                return;
            }

            var artistProfile = _context.ArtistProfiles
                .FirstOrDefault(a => a.UserId == Application.CurrentUser.UserId);

            if (artistProfile == null)
            {
                MessageBox.Show("У вас нет профиля художника. Создайте профиль художника сначала.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                Close();
            }
        }

        private void SelectImageButton_Click(object sender, RoutedEventArgs e)
        {
            var openFileDialog = new OpenFileDialog
            {
                Filter = "Image Files|*.jpg;*.jpeg;*.png;*.bmp|All Files|*.*",
                Title = "Выберите изображение картины"
            };

            if (openFileDialog.ShowDialog() == true)
            {
                ImagePathTextBox.Text = openFileDialog.FileName;
                LoadImagePreview(openFileDialog.FileName);
            }
        }

        private void LoadImagePreview(string imagePath)
        {
            try
            {
                if (File.Exists(imagePath))
                {
                    _imagePreview = new BitmapImage();
                    _imagePreview.BeginInit();
                    _imagePreview.UriSource = new Uri(imagePath, UriKind.Absolute);
                    _imagePreview.CacheOption = BitmapCacheOption.OnLoad;
                    _imagePreview.EndInit();
                    PreviewImage.Source = _imagePreview;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки изображения: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void IsForSaleCheckBox_Checked(object sender, RoutedEventArgs e)
        {
            // Дополнительная логика если нужно
        }

        private void IsForSaleCheckBox_Unchecked(object sender, RoutedEventArgs e)
        {
            // Дополнительная логика если нужно
        }

        private async void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (!ValidateInput())
                    return;

                await SaveArtwork();

                string message = _isEditing ? "Картина успешно обновлена!" : "Картина успешно добавлена!";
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
                MessageBox.Show("Введите название картины", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return false;
            }

            if (string.IsNullOrWhiteSpace(ImagePathTextBox.Text))
            {
                MessageBox.Show("Выберите изображение картины", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return false;
            }

            // Проверяем цену только если чекбокс отмечен ИЛИ если введена цена
            if (IsForSaleCheckBox.IsChecked == true || !string.IsNullOrWhiteSpace(PriceTextBox.Text))
            {
                if (!decimal.TryParse(PriceTextBox.Text, out decimal price) || price <= 0)
                {
                    MessageBox.Show("Введите корректную цену (положительное число)", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                    return false;
                }
            }

            return true;
        }

        private async Task SaveArtwork()
        {
            var artistProfile = _context.ArtistProfiles
                .FirstOrDefault(a => a.UserId == Application.CurrentUser.UserId);

            if (artistProfile == null)
                throw new Exception("Профиль художника не найден");

            bool isForSale = IsForSaleCheckBox.IsChecked == true || !string.IsNullOrWhiteSpace(PriceTextBox.Text);
            decimal? price = null;

            if (isForSale && decimal.TryParse(PriceTextBox.Text, out decimal parsedPrice))
            {
                price = parsedPrice;
            }

            string imagePath = ImagePathTextBox.Text;

            // Копируем изображение только если путь изменился или это новая картина
            if (!_isEditing || (_editingArtwork != null && imagePath != _editingArtwork.ImageUrl))
            {
                imagePath = await CopyImageToContentFolder(imagePath);
            }

            if (_isEditing && _editingArtwork != null)
            {
                // Редактирование существующей картины
                _editingArtwork.Title = TitleTextBox.Text.Trim();
                _editingArtwork.Description = string.IsNullOrWhiteSpace(DescriptionTextBox.Text) ? null : DescriptionTextBox.Text.Trim();
                _editingArtwork.CreationYear = int.TryParse(YearTextBox.Text, out int year) ? year : null;
                _editingArtwork.WidthCm = decimal.TryParse(WidthTextBox.Text, out decimal width) ? width : null;
                _editingArtwork.HeightCm = decimal.TryParse(HeightTextBox.Text, out decimal height) ? height : null;
                _editingArtwork.StyleId = (StyleComboBox.SelectedItem as Style)?.StyleId;
                _editingArtwork.GenreId = (GenreComboBox.SelectedItem as Genre)?.GenreId;
                _editingArtwork.TechniqueId = (TechniqueComboBox.SelectedItem as Technique)?.TechniqueId;
                _editingArtwork.ColorPalette = string.IsNullOrWhiteSpace(ColorPaletteTextBox.Text) ? null : ColorPaletteTextBox.Text.Trim();
                _editingArtwork.ImageUrl = imagePath;
                _editingArtwork.IsForSale = isForSale;
                _editingArtwork.Price = price;
            }
            else
            {
                // Создание новой картины
                var artwork = new Artwork
                {
                    ArtistId = artistProfile.ArtistId,
                    Title = TitleTextBox.Text.Trim(),
                    Description = string.IsNullOrWhiteSpace(DescriptionTextBox.Text) ? null : DescriptionTextBox.Text.Trim(),
                    CreationYear = int.TryParse(YearTextBox.Text, out int year) ? year : null,
                    WidthCm = decimal.TryParse(WidthTextBox.Text, out decimal width) ? width : null,
                    HeightCm = decimal.TryParse(HeightTextBox.Text, out decimal height) ? height : null,
                    StyleId = (StyleComboBox.SelectedItem as Style)?.StyleId,
                    GenreId = (GenreComboBox.SelectedItem as Genre)?.GenreId,
                    TechniqueId = (TechniqueComboBox.SelectedItem as Technique)?.TechniqueId,
                    ColorPalette = string.IsNullOrWhiteSpace(ColorPaletteTextBox.Text) ? null : ColorPaletteTextBox.Text.Trim(),
                    ImageUrl = imagePath,
                    IsForSale = isForSale,
                    Price = price,
                    CanBeExhibited = true,
                    IsSold = false,
                    CreatedAt = DateTime.UtcNow
                };
                _context.Artworks.Add(artwork);
            }

            await _context.SaveChangesAsync();
        }

        private async Task<string> CopyImageToContentFolder(string sourcePath)
        {
            try
            {
                string fileName = Path.GetFileName(sourcePath);
                string contentFolder = Path.Combine(Directory.GetParent(AppDomain.CurrentDomain.BaseDirectory).Parent.Parent.Parent.FullName, "Pictures", "Content");

                Directory.CreateDirectory(contentFolder);

                string destinationPath = Path.Combine(contentFolder, fileName);

                // Убедимся что файл не существует перед копированием
                if (File.Exists(destinationPath))
                {
                    // Добавим timestamp к имени файла чтобы избежать конфликтов
                    string timestamp = DateTime.Now.ToString("yyyyMMddHHmmss");
                    string newFileName = $"{Path.GetFileNameWithoutExtension(fileName)}_{timestamp}{Path.GetExtension(fileName)}";
                    destinationPath = Path.Combine(contentFolder, newFileName);
                }

                File.Copy(sourcePath, destinationPath);
                return destinationPath;
            }
            catch (Exception ex)
            {
                // Если не удалось скопировать, используем оригинальный путь
                return sourcePath;
            }
        }

        private async void DeleteButton_Click(object sender, RoutedEventArgs e)
        {
            var result = MessageBox.Show("Вы уверены, что хотите удалить эту картину? Это действие нельзя отменить.",
                "Подтверждение удаления", MessageBoxButton.YesNo, MessageBoxImage.Warning);

            if (result == MessageBoxResult.Yes)
            {
                try
                {
                    if (_editingArtwork != null)
                    {
                        _context.Artworks.Remove(_editingArtwork);
                        await _context.SaveChangesAsync();

                        MessageBox.Show("Картина успешно удалена", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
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