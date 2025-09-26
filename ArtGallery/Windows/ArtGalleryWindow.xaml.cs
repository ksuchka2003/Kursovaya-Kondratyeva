using ArtGallery.Data;
using ArtGallery.Data.Models;
using ArtGallery.Windows.Main;
using ArtGallery.Windows.User;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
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
using Application = ArtGallery.Data.Application;
using Path = System.IO.Path;
using Style = ArtGallery.Data.Models.Style;

namespace ArtGallery.Windows
{
    public partial class ArtGalleryWindow : Window
    {
        private readonly ApplicationDbContext _context;
        private List<Artwork> _allArtworks;
        private List<Genre> _genres;
        private List<Style> _styles;
        private List<Technique> _techniques;
        private ArtworkFilter _currentFilter = new ArtworkFilter();
        private bool _isFiltersInitialized = false;

        public class ArtworkFilter
        {
            public string TitlePattern { get; set; }
            public string ArtistNamePattern { get; set; }
            public int? GenreId { get; set; }
            public int? StyleId { get; set; }
            public int? TechniqueId { get; set; }
            public decimal? MinWidth { get; set; }
            public decimal? MaxWidth { get; set; }
            public decimal? MinHeight { get; set; }
            public decimal? MaxHeight { get; set; }
            public int? MinYear { get; set; }
            public int? MaxYear { get; set; }
            public decimal? MinPrice { get; set; }
            public decimal? MaxPrice { get; set; }
            public string ViewCountOrder { get; set; }
            public bool? OnlyForSale { get; set; }
        }

        public ArtGalleryWindow()
        {
            InitializeComponent();
            _context = new ApplicationDbContext();
            Loaded += ArtGalleryWindow_Loaded;
        }

        private async void ArtGalleryWindow_Loaded(object sender, RoutedEventArgs e)
        {
            if (Application.CurrentUser == null)
            {
                usernameTextBlock.Text = "Войти";
                Application.SetDefaultAvatar();
                profileImage.Source = Application.CurrentUserAvatar;
            }
            else
            {
                profileImage.Source = Application.CurrentUserAvatar;
                usernameTextBlock.Text = Application.CurrentUser.Username;
            }

            try
            {
                await LoadFilterData();
                await LoadArtworks();
                UpdateUserInfo();
                _isFiltersInitialized = true;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки данных: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async Task LoadFilterData()
        {
            _genres = await _context.Genres.OrderBy(g => g.GenreName).ToListAsync();
            _styles = await _context.Styles.OrderBy(s => s.StyleName).ToListAsync();
            _techniques = await _context.Techniques.OrderBy(t => t.TechniqueName).ToListAsync();

            // Создаем списки с пустыми элементами
            var genresWithAll = new List<Genre> { new Genre { GenreId = 0, GenreName = "Все жанры" } };
            genresWithAll.AddRange(_genres);

            var stylesWithAll = new List<Style> { new Style { StyleId = 0, StyleName = "Все стили" } };
            stylesWithAll.AddRange(_styles);

            var techniquesWithAll = new List<Technique> { new Technique { TechniqueId = 0, TechniqueName = "Все техники" } };
            techniquesWithAll.AddRange(_techniques);

            GenreFilterComboBox.ItemsSource = genresWithAll;
            StyleFilterComboBox.ItemsSource = stylesWithAll;
            TechniqueFilterComboBox.ItemsSource = techniquesWithAll;

            GenreFilterComboBox.SelectedIndex = 0;
            StyleFilterComboBox.SelectedIndex = 0;
            TechniqueFilterComboBox.SelectedIndex = 0;
            ViewCountComboBox.SelectedIndex = 0;
        }

        private void UpdateUserInfo()
        {
            if (Application.CurrentUser != null)
            {
                usernameTextBlock.Text = Application.CurrentUser.Username;
            }
        }

        private async Task LoadArtworks()
        {
            var query = _context.Artworks
                .Include(a => a.Artist)
                .Include(a => a.Style)
                .Include(a => a.Genre)
                .Include(a => a.Technique)
                .Where(a => a.ImageUrl != null && a.ImageUrl != "");

            _allArtworks = await query.ToListAsync();
            ApplyFilters();
        }

        private void ApplyFilters()
        {
            if (_allArtworks == null) return;

            var filtered = _allArtworks.AsEnumerable();

            // Фильтр по названию (символьный шаблон)
            if (!string.IsNullOrWhiteSpace(_currentFilter.TitlePattern))
            {
                filtered = filtered.Where(a => a.Title.Contains(_currentFilter.TitlePattern, StringComparison.OrdinalIgnoreCase));
            }

            // Фильтр по имени художника (символьный шаблон)
            if (!string.IsNullOrWhiteSpace(_currentFilter.ArtistNamePattern))
            {
                filtered = filtered.Where(a => a.Artist.FullName.Contains(_currentFilter.ArtistNamePattern, StringComparison.OrdinalIgnoreCase));
            }

            // Фильтр по жанру
            if (_currentFilter.GenreId.HasValue && _currentFilter.GenreId > 0)
            {
                filtered = filtered.Where(a => a.GenreId == _currentFilter.GenreId);
            }

            // Фильтр по стилю
            if (_currentFilter.StyleId.HasValue && _currentFilter.StyleId > 0)
            {
                filtered = filtered.Where(a => a.StyleId == _currentFilter.StyleId);
            }

            // Фильтр по технике
            if (_currentFilter.TechniqueId.HasValue && _currentFilter.TechniqueId > 0)
            {
                filtered = filtered.Where(a => a.TechniqueId == _currentFilter.TechniqueId);
            }

            // Фильтр по ширине
            if (_currentFilter.MinWidth.HasValue)
            {
                filtered = filtered.Where(a => a.WidthCm >= _currentFilter.MinWidth);
            }
            if (_currentFilter.MaxWidth.HasValue)
            {
                filtered = filtered.Where(a => a.WidthCm <= _currentFilter.MaxWidth);
            }

            // Фильтр по высоте
            if (_currentFilter.MinHeight.HasValue)
            {
                filtered = filtered.Where(a => a.HeightCm >= _currentFilter.MinHeight);
            }
            if (_currentFilter.MaxHeight.HasValue)
            {
                filtered = filtered.Where(a => a.HeightCm <= _currentFilter.MaxHeight);
            }

            // Фильтр по году
            if (_currentFilter.MinYear.HasValue)
            {
                filtered = filtered.Where(a => a.CreationYear >= _currentFilter.MinYear);
            }
            if (_currentFilter.MaxYear.HasValue)
            {
                filtered = filtered.Where(a => a.CreationYear <= _currentFilter.MaxYear);
            }

            if (_currentFilter.MinPrice.HasValue)
            {
                filtered = filtered.Where(a => a.Price >= _currentFilter.MinPrice);
            }
            if (_currentFilter.MaxPrice.HasValue)
            {
                filtered = filtered.Where(a => a.Price <= _currentFilter.MaxPrice);
            }

            // Фильтр "Только в продаже"
            if (_currentFilter.OnlyForSale == true)
            {
                filtered = filtered.Where(a => a.IsForSale == true);
            }

            // Сортировка по просмотрам
            if (!string.IsNullOrEmpty(_currentFilter.ViewCountOrder))
            {
                if (_currentFilter.ViewCountOrder == "asc")
                {
                    filtered = filtered.OrderBy(a => a.ViewCount ?? 0);
                }
                else if (_currentFilter.ViewCountOrder == "desc")
                {
                    filtered = filtered.OrderByDescending(a => a.ViewCount ?? 0);
                }
            }
            else
            {
                filtered = filtered.OrderByDescending(a => a.CreatedAt);
            }

            ArtworksItemsControl.ItemsSource = filtered.ToList();
        }

        private void Filter_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (!_isFiltersInitialized) return;
            UpdateFilterFromUI();
            ApplyFilters();
        }

        private void Filter_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!_isFiltersInitialized) return;
            UpdateFilterFromUI();
            ApplyFilters();
        }

        private void UpdateFilterFromUI()
        {
            // Проверяем, что элементы управления инициализированы
            if (TitleFilterTextBox == null || ArtistFilterTextBox == null ||
                GenreFilterComboBox == null || StyleFilterComboBox == null ||
                TechniqueFilterComboBox == null || ViewCountComboBox == null)
                return;

            _currentFilter.TitlePattern = TitleFilterTextBox.Text;
            _currentFilter.ArtistNamePattern = ArtistFilterTextBox.Text;

            if (GenreFilterComboBox.SelectedItem is Genre selectedGenre && selectedGenre.GenreId > 0)
                _currentFilter.GenreId = selectedGenre.GenreId;
            else
                _currentFilter.GenreId = null;

            if (StyleFilterComboBox.SelectedItem is Style selectedStyle && selectedStyle.StyleId > 0)
                _currentFilter.StyleId = selectedStyle.StyleId;
            else
                _currentFilter.StyleId = null;

            if (TechniqueFilterComboBox.SelectedItem is Technique selectedTechnique && selectedTechnique.TechniqueId > 0)
                _currentFilter.TechniqueId = selectedTechnique.TechniqueId;
            else
                _currentFilter.TechniqueId = null;

            // Парсим числовые значения с проверкой на null
            _currentFilter.MinWidth = decimal.TryParse(MinWidthTextBox?.Text, out decimal minWidth) ? minWidth : (decimal?)null;
            _currentFilter.MaxWidth = decimal.TryParse(MaxWidthTextBox?.Text, out decimal maxWidth) ? maxWidth : (decimal?)null;
            _currentFilter.MinHeight = decimal.TryParse(MinHeightTextBox?.Text, out decimal minHeight) ? minHeight : (decimal?)null;
            _currentFilter.MaxHeight = decimal.TryParse(MaxHeightTextBox?.Text, out decimal maxHeight) ? maxHeight : (decimal?)null;
            _currentFilter.MinYear = int.TryParse(MinYearTextBox?.Text, out int minYear) ? minYear : (int?)null;
            _currentFilter.MaxYear = int.TryParse(MaxYearTextBox?.Text, out int maxYear) ? maxYear : (int?)null;
            _currentFilter.MinPrice = decimal.TryParse(MinPriceTextBox?.Text, out decimal minPrice) ? minPrice : (decimal?)null;
            _currentFilter.MaxPrice = decimal.TryParse(MaxPriceTextBox?.Text, out decimal maxPrice) ? maxPrice : (decimal?)null;

            _currentFilter.OnlyForSale = OnlyForSaleCheckBox.IsChecked;

            // Сортировка по просмотрам
            if (ViewCountComboBox.SelectedIndex == 1)
                _currentFilter.ViewCountOrder = "asc";
            else if (ViewCountComboBox.SelectedIndex == 2)
                _currentFilter.ViewCountOrder = "desc";
            else
                _currentFilter.ViewCountOrder = null;
        }

        private void Filter_Checked(object sender, RoutedEventArgs e)
        {
            if (!_isFiltersInitialized) return;
            UpdateFilterFromUI();
            ApplyFilters();
        }

        private void ResetFilters_Click(object sender, RoutedEventArgs e)
        {
            if (!_isFiltersInitialized) return;

            TitleFilterTextBox.Text = "";
            ArtistFilterTextBox.Text = "";
            GenreFilterComboBox.SelectedIndex = 0;
            StyleFilterComboBox.SelectedIndex = 0;
            TechniqueFilterComboBox.SelectedIndex = 0;
            MinWidthTextBox.Text = "";
            MaxWidthTextBox.Text = "";
            MinHeightTextBox.Text = "";
            MaxHeightTextBox.Text = "";
            MinYearTextBox.Text = "";
            MaxYearTextBox.Text = "";
            ViewCountComboBox.SelectedIndex = 0;
            MinPriceTextBox.Text = "";
            MaxPriceTextBox.Text = "";
            OnlyForSaleCheckBox.IsChecked = false;

            _currentFilter = new ArtworkFilter();
            ApplyFilters();
        }

        private void NumberValidationTextBox(object sender, TextCompositionEventArgs e)
        {
            e.Handled = !char.IsDigit(e.Text, 0);
        }

        private void DecimalValidationTextBox(object sender, TextCompositionEventArgs e)
        {
            var textBox = sender as TextBox;
            if (textBox == null) return;

            var fullText = textBox.Text + e.Text;
            e.Handled = !double.TryParse(fullText, out _);
        }

        private void FilterButton_Click(object sender, RoutedEventArgs e)
        {
            FilterPanel.Visibility = FilterPanel.Visibility == Visibility.Visible
                ? Visibility.Collapsed
                : Visibility.Visible;
        }

        // Обработчик загрузки изображения
        private void ArtworkImage_Loaded(object sender, RoutedEventArgs e)
        {
            if (sender is Image image && image.DataContext is Artwork artwork)
            {
                SetImageSource(image, artwork.ImageUrl);
            }
        }

        // Обработчик загрузки элемента картины
        private void ArtworkItem_Loaded(object sender, RoutedEventArgs e)
        {
            if (sender is Border border && border.DataContext is Artwork artwork)
            {
                // Управляем видимостью панели цены
                var pricePanel = FindVisualChild<StackPanel>(border, "PricePanel");
                if (pricePanel != null)
                {
                    pricePanel.Visibility = (artwork.IsForSale == true && artwork.Price > 0)
                        ? Visibility.Visible
                        : Visibility.Collapsed;
                }
            }
        }

        // Вспомогательный метод для поиска дочерных элементов
        private T FindVisualChild<T>(DependencyObject parent, string childName) where T : DependencyObject
        {
            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
            {
                var child = VisualTreeHelper.GetChild(parent, i);
                if (child is T result && (result as FrameworkElement)?.Name == childName)
                {
                    return result;
                }

                var descendant = FindVisualChild<T>(child, childName);
                if (descendant != null)
                {
                    return descendant;
                }
            }
            return null;
        }

        private void SetImageSource(Image image, string imagePath)
        {
            try
            {
                string fullPath = GetImagePath(imagePath);
                Debug.WriteLine(fullPath);
                if (File.Exists(fullPath))
                {
                    var bitmap = new BitmapImage();
                    bitmap.BeginInit();
                    bitmap.UriSource = new Uri(fullPath, UriKind.Absolute);
                    bitmap.CacheOption = BitmapCacheOption.OnLoad;
                    bitmap.EndInit();
                    image.Source = bitmap;
                }
                else
                {
                    SetDefaultImage(image);
                }
            }
            catch
            {
                SetDefaultImage(image);
            }
        }

        private string GetImagePath(string imagePath)
        {
            // Извлекаем только имя файла (на случай если в БД хранятся URL)
            string fileName = Path.GetFileName(imagePath);

            // 1. Проверяем оригинальный путь
            if (File.Exists(imagePath))
            {
                Debug.WriteLine($"Найден по оригинальному пути: {imagePath}");
                return imagePath;
            }

            // 2. Получаем корневую директорию проекта (поднимаемся на 3 уровня вверх из bin/Debug)
            string projectRoot = Directory.GetParent(AppDomain.CurrentDomain.BaseDirectory).Parent.Parent.Parent.FullName;

            // 3. Путь от корня проекта к Pictures/Content
            string projectContentPath = Path.Combine(projectRoot, "Pictures", "Content", fileName);
            if (File.Exists(projectContentPath))
            {
                Debug.WriteLine($"Найден по пути проекта: {projectContentPath}");
                return projectContentPath;
            }

            // 4. Путь от корня проекта к Pictures/Artworks
            string projectArtworksPath = Path.Combine(projectRoot, "Pictures", "Artworks", fileName);
            if (File.Exists(projectArtworksPath))
            {
                Debug.WriteLine($"Найден по пути artworks: {projectArtworksPath}");
                return projectArtworksPath;
            }

            // 5. Абсолютный путь (для надежности)
            string absolutePath = @"C:\Users\kseni\Desktop\Kursovaya\ArtGallery\Pictures\Content\" + fileName;
            if (File.Exists(absolutePath))
            {
                Debug.WriteLine($"Найден по абсолютному пути: {absolutePath}");
                return absolutePath;
            }

            // 6. Отладочная информация
            Debug.WriteLine($"Базовая директория: {AppDomain.CurrentDomain.BaseDirectory}");
            Debug.WriteLine($"Корень проекта: {projectRoot}");
            Debug.WriteLine($"Оригинальный путь: {imagePath}");
            Debug.WriteLine($"Имя файла: {fileName}");
            Debug.WriteLine($"Путь от проекта: {projectContentPath}");
            Debug.WriteLine($"Абсолютный путь: {absolutePath}");

            // 7. Возвращаем дефолтное изображение
            return GetDefaultImagePath();
        }

        private string GetDefaultImagePath()
        {
            // Получаем корневую директорию проекта
            string projectRoot = Directory.GetParent(AppDomain.CurrentDomain.BaseDirectory).Parent.Parent.Parent.FullName;

            string[] defaultPaths =
            {
                Path.Combine(projectRoot, "Pictures", "Системки", "default.png"),
                Path.Combine("Pictures", "Системки", "default.png"),
                @"C:\Users\kseni\Desktop\Kursovaya\ArtGallery\Pictures\Системки\default.png"
            };

            foreach (var path in defaultPaths)
            {
                if (File.Exists(path))
                {
                    Debug.WriteLine($"Используется дефолтное изображение: {path}");
                    return path;
                }
            }

            Debug.WriteLine("Дефолтное изображение не найдено!");
            return null;
        }

        private void SetDefaultImage(Image image)
        {
            try
            {
                string[] defaultPaths =
                {
                    Path.Combine("Pictures", "Системки", "default.png"),
                    Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Pictures", "Системки", "default.png"),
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

       

        private void ArtworksButton_Click(object sender, RoutedEventArgs e)
        {
            ArtworksItemsControl.ItemsSource = _allArtworks;
        }

        private void ProfileButton_Click(object sender, RoutedEventArgs e)
        {
            if (Application.CurrentUser == null)
            {
                var authorizationwindow = new Authorization();
                authorizationwindow.Show();
                this.Close();
            }
            else
            {
                var userProfileWindow = new UserProfile();
                userProfileWindow.Show();
                this.Close();
            }
        }

       

      

        private void Button_Click(object sender, RoutedEventArgs e)
        {
        }

        private async void ArtworkBlock_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (sender is Border border && border.DataContext is Artwork artwork)
            {
                await IncreaseViewCount(artwork);
                OpenArtworkDetails(artwork);
            }
        }

        private async Task IncreaseViewCount(Artwork artwork)
        {
            try
            {
                // Находим картину в базе данных
                var dbArtwork = await _context.Artworks.FindAsync(artwork.ArtworkId);
                if (dbArtwork != null)
                {
                    // Увеличиваем счетчик просмотров
                    dbArtwork.ViewCount = (dbArtwork.ViewCount ?? 0) + 1;

                    // Сохраняем изменения
                    await _context.SaveChangesAsync();

                    // Обновляем данные в локальной коллекции
                    artwork.ViewCount = dbArtwork.ViewCount;

                    // Обновляем отображение
                    ArtworksItemsControl.Items.Refresh();
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Ошибка при увеличении счетчика просмотров: {ex.Message}");
            }
        }

        private void OpenArtworkDetails(Artwork artwork)
        {
            var artworkWindow = new ArtworkDetailWindow(artwork.ArtworkId);
            artworkWindow.Show();
        }

        private void MainGalleryWindow_Click(object sender, RoutedEventArgs e)
        {
            var mainWindow = new MainGallery();
            mainWindow.Show();
            this.Close();
        }
    }
    public class NullToVisibilityConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return value != null ? Visibility.Visible : Visibility.Collapsed;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}