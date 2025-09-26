using ArtGallery.Data;
using ArtGallery.Data.Models;
using ArtGallery.Windows.User;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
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
using static ArtGallery.Windows.Main.ExhibitionsWindow;
using Application = ArtGallery.Data.Application;

namespace ArtGallery.Windows.Main
{
    /// <summary>
    /// Логика взаимодействия для MainGallery.xaml
    /// </summary>
    public partial class MainGallery : Window
    {
        private ObservableCollection<Exhibition> _exhibitions;
        private int _currentExhibitionsIndex = 0;
        private const int _exhibitionsPerPage = 3;

        private readonly ApplicationDbContext _context;
        private ObservableCollection<Artwork> _popularArtworks;
        private int _currentPopularIndex = 0;
        private const int _itemsPerPage = 4;

        private ObservableCollection<ArtistProfile> _artists;
        private int _currentArtistsIndex = 0;
        private const int _artistsPerPage = 4;

        public MainGallery()
        {
            InitializeComponent();
            _context = new ApplicationDbContext();
            _popularArtworks = new ObservableCollection<Artwork>();
            _artists = new ObservableCollection<ArtistProfile>();
            _exhibitions = new ObservableCollection<Exhibition>();// Добавьте эту строк
            Loaded += MainGallery_Loaded;
            if(Application.CurrentUser == null)
                Application.SetDefaultAvatar();
            profileImage.Source = Application.CurrentUserAvatar;


        }

        private async void MainGallery_Loaded(object sender, RoutedEventArgs e)
        {
            if (Application.CurrentUser == null)
            {
                usernameTextBlock.Text = "Войти";
            }
            else
            {
                profileImage.Source = Application.CurrentUserAvatar;
                usernameTextBlock.Text = Application.CurrentUser.Username;
            }

            try
            {
                await LoadPopularArtworks();
                await LoadArtists();
                await LoadExhibitions();
                UpdateNavigationButtons();
                UpdateArtistsNavigationButtons();
                UpdateExhibitionsNavigationButtons();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки данных: {ex.Message}", "Ошибка",
                                MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async Task LoadPopularArtworks()
        {
            var artworks = await _context.Artworks
                .Include(a => a.Artist)
                .Where(a => a.ViewCount > 0 && a.ImageUrl != null && a.ImageUrl != "")
                .OrderByDescending(a => a.ViewCount)
                .ThenByDescending(a => a.CreatedAt)
                .Take(20) // Берем топ 20 самых популярных
                .ToListAsync();

            _popularArtworks.Clear();
            foreach (var artwork in artworks)
            {
                _popularArtworks.Add(artwork);
            }

            PopularArtworksList.ItemsSource = _popularArtworks;
            ShowCurrentPopularItems();
        }

        private void ShowCurrentPopularItems()
        {
            var visibleItems = _popularArtworks
                .Skip(_currentPopularIndex * _itemsPerPage)
                .Take(_itemsPerPage)
                .ToList();

            PopularArtworksList.ItemsSource = visibleItems;
        }

        private void UpdateNavigationButtons()
        {
            PrevButton.IsEnabled = _currentPopularIndex > 0;
            NextButton.IsEnabled = (_currentPopularIndex + 1) * _itemsPerPage < _popularArtworks.Count;
        }

        

        private void PrevButton_Click(object sender, RoutedEventArgs e)
        {
            if (_currentPopularIndex > 0)
            {
                _currentPopularIndex--;
                ShowCurrentPopularItems();
                UpdateNavigationButtons();
            }
        }

        private void NextButton_Click(object sender, RoutedEventArgs e)
        {
            if ((_currentPopularIndex + 1) * _itemsPerPage < _popularArtworks.Count)
            {
                _currentPopularIndex++;
                ShowCurrentPopularItems();
                UpdateNavigationButtons();
            }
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

        private async void ArtworkCard_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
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
                    PopularArtworksList.Items.Refresh();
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

        private async Task LoadArtists()
        {
            var artists = await _context.ArtistProfiles
                .Include(a => a.Artworks)
                .Where(a => a.Artworks.Count > 0 && a.Status == "approved")
                .OrderByDescending(a => a.Artworks.Count)
                .ThenByDescending(a => a.CreatedAt)
                .Take(20) // Берем топ 20 художников
                .ToListAsync();

            _artists.Clear();
            foreach (var artist in artists)
            {
                _artists.Add(artist);
            }

            ShowCurrentArtists();
        }

        // Метод для отображения текущей страницы художников
        private void ShowCurrentArtists()
        {
            var visibleArtists = _artists
                .Skip(_currentArtistsIndex * _artistsPerPage)
                .Take(_artistsPerPage)
                .ToList();

            ArtistsList.ItemsSource = visibleArtists;
        }

        // Метод для обновления состояния кнопок навигации художников
        private void UpdateArtistsNavigationButtons()
        {
            ArtistsPrevButton.IsEnabled = _currentArtistsIndex > 0;
            ArtistsNextButton.IsEnabled = (_currentArtistsIndex + 1) * _artistsPerPage < _artists.Count;
        }

        // Обработчики кнопок навигации для художников
        private void ArtistsPrevButton_Click(object sender, RoutedEventArgs e)
        {
            if (_currentArtistsIndex > 0)
            {
                _currentArtistsIndex--;
                ShowCurrentArtists();
                UpdateArtistsNavigationButtons();
            }
        }

        private void ArtistsNextButton_Click(object sender, RoutedEventArgs e)
        {
            if ((_currentArtistsIndex + 1) * _artistsPerPage < _artists.Count)
            {
                _currentArtistsIndex++;
                ShowCurrentArtists();
                UpdateArtistsNavigationButtons();
            }
        }

        // Метод для загрузки изображений художников
        private void ArtistImage_Loaded(object sender, RoutedEventArgs e)
        {
            if (sender is Image image && image.DataContext is ArtistProfile artist)
            {
                SetArtistImageSource(image, artist.PhotoUrl);
            }
        }

        private void SetArtistImageSource(Image image, string imagePath)
        {
            try
            {
                if (string.IsNullOrEmpty(imagePath))
                {
                    SetDefaultArtistImage(image);
                    return;
                }

                // Используем тот же подход, что и для картин
                string fullPath = GetArtistImagePath(imagePath);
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
                    SetDefaultArtistImage(image);
                }
            }
            catch
            {
                SetDefaultArtistImage(image);
            }
        }

        private string GetArtistImagePath(string imagePath)
        {
            string fileName = Path.GetFileName(imagePath);

            // Проверяем оригинальный путь
            if (File.Exists(imagePath)) return imagePath;

            string projectRoot = Directory.GetParent(AppDomain.CurrentDomain.BaseDirectory).Parent.Parent.Parent.FullName;

            // Проверяем различные возможные пути для аватаров художников
            string[] possiblePaths = {
        Path.Combine(projectRoot, "Pictures", "Artists", fileName),
        Path.Combine(projectRoot, "Pictures", "Avatars", fileName),
        Path.Combine(projectRoot, "Pictures", "Content", fileName),
        Path.Combine(projectRoot, "Pictures", "Artist", fileName),
        Path.Combine("Pictures", "Artists", fileName),
        Path.Combine("Pictures", "Avatars", fileName),
        Path.Combine("Pictures", "Content", fileName),
        @"C:\Users\kseni\Desktop\Kursovaya\ArtGallery\Pictures\Artists\" + fileName,
        @"C:\Users\kseni\Desktop\Kursovaya\ArtGallery\Pictures\Avatars\" + fileName,
        @"C:\Users\kseni\Desktop\Kursovaya\ArtGallery\Pictures\Content\" + fileName
    };

            foreach (var path in possiblePaths)
            {
                if (File.Exists(path)) return path;
            }

            return imagePath; // Возвращаем оригинальный путь, если файл не найден
        }

        private void SetDefaultArtistImage(Image image)
        {
            try
            {
                // Используем тот же default путь, что и для картин
                string defaultPath = GetDefaultImagePath();
                if (File.Exists(defaultPath))
                {
                    var bitmap = new BitmapImage();
                    bitmap.BeginInit();
                    bitmap.UriSource = new Uri(defaultPath, UriKind.Absolute);
                    bitmap.CacheOption = BitmapCacheOption.OnLoad;
                    bitmap.EndInit();
                    image.Source = bitmap;
                }
                else
                {
                    // Запасной вариант - создаем изображение с эмодзи
                    CreateEmojiImage(image);
                }
            }
            catch
            {
                CreateEmojiImage(image);
            }
        }

        private void CreateEmojiImage(Image image)
        {
            try
            {
                var drawingVisual = new DrawingVisual();
                using (var drawingContext = drawingVisual.RenderOpen())
                {
                    // Рисуем фон
                    drawingContext.DrawRectangle(
                        new SolidColorBrush((Color)ColorConverter.ConvertFromString("#8c6d46")),
                        null,
                        new Rect(0, 0, 120, 120));

                    // Рисуем эмодзи
                    var formattedText = new FormattedText(
                        "👨‍🎨",
                        System.Globalization.CultureInfo.CurrentCulture,
                        FlowDirection.LeftToRight,
                        new Typeface("Segoe UI Emoji"),
                        40,
                        Brushes.White,
                        96); // Pixels per inch

                    drawingContext.DrawText(formattedText, new Point(40, 40));
                }

                var renderTarget = new RenderTargetBitmap(120, 120, 96, 96, PixelFormats.Pbgra32);
                renderTarget.Render(drawingVisual);

                image.Source = renderTarget;
            }
            catch
            {
                image.Source = null;
            }
        }



     

        // Обработчик клика по карточке художника
        private void ArtistCard_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            if (sender is Border border && border.DataContext is ArtistProfile artist)
            {
                OpenArtistDetails(artist);
            }
        }

        private void OpenArtistDetails(ArtistProfile artist)
        {
            // Здесь реализуйте открытие страницы художника
            var artistProfileWindow = new ArtistProfileDetailWindow(artist.ArtistId);
            artistProfileWindow.Show();
        }

        private void ExhibitionCard_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            if (sender is Border border && border.DataContext is Exhibition exhibition)
            {
                OpenExhibitionDetails(exhibition.ExhibitionId);
            }
        }

        private void OpenExhibitionDetails(int exhibitionId)
        {
            var exhibitionDetailWindow = new ExhibitionDetailWindow(exhibitionId);
            exhibitionDetailWindow.Show();
        }

        private void Button_Click(object sender, RoutedEventArgs e)
        {
            var artGalleryWindow = new ArtGalleryWindow();
            artGalleryWindow.Show();
            this.Close();
        }

        private void Exibition_Click(object sender, RoutedEventArgs e)
        {
            var exibitionWindow = new ExhibitionsWindow();
            exibitionWindow.Show();
            this.Close();
        }

        private void ArtworkImage_Loaded(object sender, RoutedEventArgs e)
        {
            if (sender is Image image && image.DataContext is Artwork artwork)
            {
                SetImageSource(image, artwork.ImageUrl);
            }
        }

        private void SetImageSource(Image image, string imagePath)
        {
            try
            {
                if (string.IsNullOrEmpty(imagePath))
                {
                    SetDefaultImage(image);
                    return;
                }

                string fullPath = GetImagePath(imagePath);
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
            // Ваша реализация из ArtGalleryWindow
            string fileName = Path.GetFileName(imagePath);

            if (File.Exists(imagePath)) return imagePath;

            string projectRoot = Directory.GetParent(AppDomain.CurrentDomain.BaseDirectory).Parent.Parent.Parent.FullName;
            string projectContentPath = Path.Combine(projectRoot, "Pictures", "Content", fileName);
            if (File.Exists(projectContentPath)) return projectContentPath;

            string projectArtworksPath = Path.Combine(projectRoot, "Pictures", "Artworks", fileName);
            if (File.Exists(projectArtworksPath)) return projectArtworksPath;

            return GetDefaultImagePath();
        }

        private string GetDefaultImagePath()
        {
            string projectRoot = Directory.GetParent(AppDomain.CurrentDomain.BaseDirectory).Parent.Parent.Parent.FullName;
            return Path.Combine(projectRoot, "Pictures", "Системки", "default.png");
        }

        private void SetDefaultImage(Image image)
        {
            try
            {
                string defaultPath = GetDefaultImagePath();
                if (File.Exists(defaultPath))
                {
                    var bitmap = new BitmapImage();
                    bitmap.BeginInit();
                    bitmap.UriSource = new Uri(defaultPath, UriKind.Absolute);
                    bitmap.CacheOption = BitmapCacheOption.OnLoad;
                    bitmap.EndInit();
                    image.Source = bitmap;
                }
            }
            catch
            {
                image.Source = null;
            }
        }
        
        private async Task LoadExhibitions()
        {
            var currentDate = DateOnly.FromDateTime(DateTime.Now);

            var exhibitions = await _context.Exhibitions
                .Include(e => e.ExhibitionArtworks)
                .Include(e => e.Expert)
                .Where(e => e.IsPublished == true &&
                           e.EndDate >= currentDate && // Только текущие и будущие выставки
                           e.CoverImageUrl != null &&
                           e.CoverImageUrl != "")
                .OrderBy(e => e.EndDate) // Сортировка по возрастанию даты окончания
                .ThenByDescending(e => e.StartDate)
                .Take(15) // Берем 15 ближайших выставок
                .ToListAsync();

            _exhibitions.Clear();
            foreach (var exhibition in exhibitions)
            {
                _exhibitions.Add(exhibition);
            }

            ShowCurrentExhibitions();
        }

        // Метод для отображения текущей страницы выставок
       private void ShowCurrentExhibitions()
{
    try
    {
        if (_exhibitions == null || _exhibitions.Count == 0)
        {
            Debug.WriteLine("Нет выставок для отображения в ShowCurrentExhibitions");
            ExhibitionsList.ItemsSource = null;
            return;
        }

        var visibleExhibitions = _exhibitions
            .Skip(_currentExhibitionsIndex * _exhibitionsPerPage)
            .Take(_exhibitionsPerPage)
            .ToList();

        Debug.WriteLine($"Показываем выставки: {visibleExhibitions.Count}, страница: {_currentExhibitionsIndex}");

        ExhibitionsList.ItemsSource = visibleExhibitions;
    }
    catch (Exception ex)
    {
        Debug.WriteLine($"Ошибка в ShowCurrentExhibitions: {ex.Message}");
    }
}

        // Метод для обновления состояния кнопок навигации выставок
        private void UpdateExhibitionsNavigationButtons()
        {
            ExhibitionsPrevButton.IsEnabled = _currentExhibitionsIndex > 0;
            ExhibitionsNextButton.IsEnabled = (_currentExhibitionsIndex + 1) * _exhibitionsPerPage < _exhibitions.Count;
        }

        // Обработчики кнопок навигации для выставок
        private void ExhibitionsPrevButton_Click(object sender, RoutedEventArgs e)
        {
            if (_currentExhibitionsIndex > 0)
            {
                _currentExhibitionsIndex--;
                ShowCurrentExhibitions();
                UpdateExhibitionsNavigationButtons();
            }
        }

        private void ExhibitionsNextButton_Click(object sender, RoutedEventArgs e)
        {
            if ((_currentExhibitionsIndex + 1) * _exhibitionsPerPage < _exhibitions.Count)
            {
                _currentExhibitionsIndex++;
                ShowCurrentExhibitions();
                UpdateExhibitionsNavigationButtons();
            }
        }

        // Метод для загрузки изображений выставок
        private void ExhibitionImage_Loaded(object sender, RoutedEventArgs e)
        {
            if (sender is Image image && image.DataContext is Exhibition exhibition)
            {
                SetExhibitionImageSource(image, exhibition.CoverImageUrl);
            }
        }

        private void SetExhibitionImageSource(Image image, string imagePath)
        {
            try
            {
                if (string.IsNullOrEmpty(imagePath))
                {
                    SetDefaultExhibitionImage(image);
                    return;
                }

                string fullPath = GetExhibitionImagePath(imagePath);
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
                    SetDefaultExhibitionImage(image);
                }
            }
            catch
            {
                SetDefaultExhibitionImage(image);
            }
        }

        private string GetExhibitionImagePath(string imagePath)
        {
            string fileName = Path.GetFileName(imagePath);

            // Проверяем оригинальный путь
            if (File.Exists(imagePath)) return imagePath;

            string projectRoot = Directory.GetParent(AppDomain.CurrentDomain.BaseDirectory).Parent.Parent.Parent.FullName;

            // Проверяем различные возможные пути для изображений выставок
            string[] possiblePaths = {
        Path.Combine(projectRoot, "Pictures", "Exhibitions", fileName),
        Path.Combine(projectRoot, "Pictures", "Content", fileName),
        Path.Combine(projectRoot, "Pictures", "Exhibition", fileName),
        Path.Combine("Pictures", "Exhibitions", fileName),
        Path.Combine("Pictures", "Content", fileName),
        @"C:\Users\kseni\Desktop\Kursovaya\ArtGallery\Pictures\Exhibitions\" + fileName,
        @"C:\Users\kseni\Desktop\Kursovaya\ArtGallery\Pictures\Content\" + fileName
    };

            foreach (var path in possiblePaths)
            {
                if (File.Exists(path)) return path;
            }

            return imagePath;
        }

        private void SetDefaultExhibitionImage(Image image)
        {
            try
            {
                // Пробуем найти специальное изображение для выставок
                string[] defaultExhibitionPaths = {
            Path.Combine("Pictures", "Системки", "default_exhibition.png"),
            Path.Combine("Pictures", "System", "default_exhibition.png"),
            @"C:\Users\kseni\Desktop\Kursovaya\ArtGallery\Pictures\Системки\default_exhibition.png"
        };

                foreach (var path in defaultExhibitionPaths)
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

                // Если не нашли специальное, используем обычное default
                string defaultPath = GetDefaultImagePath();
                if (File.Exists(defaultPath))
                {
                    var bitmap = new BitmapImage();
                    bitmap.BeginInit();
                    bitmap.UriSource = new Uri(defaultPath, UriKind.Absolute);
                    bitmap.CacheOption = BitmapCacheOption.OnLoad;
                    bitmap.EndInit();
                    image.Source = bitmap;
                }
                else
                {
                    CreateExhibitionEmojiImage(image);
                }
            }
            catch
            {
                CreateExhibitionEmojiImage(image);
            }
        }

        private void CreateExhibitionEmojiImage(Image image)
        {
            try
            {
                var drawingVisual = new DrawingVisual();
                using (var drawingContext = drawingVisual.RenderOpen())
                {
                    // Рисуем фон
                    drawingContext.DrawRectangle(
                        new SolidColorBrush((Color)ColorConverter.ConvertFromString("#8c6d46")),
                        null,
                        new Rect(0, 0, 300, 180));

                    // Рисуем эмодзи выставки
                    var formattedText = new FormattedText(
                        "🎪",
                        System.Globalization.CultureInfo.CurrentCulture,
                        FlowDirection.LeftToRight,
                        new Typeface("Segoe UI Emoji"),
                        60,
                        Brushes.White,
                        96);

                    drawingContext.DrawText(formattedText, new Point(120, 60));
                }

                var renderTarget = new RenderTargetBitmap(300, 180, 96, 96, PixelFormats.Pbgra32);
                renderTarget.Render(drawingVisual);

                image.Source = renderTarget;
            }
            catch
            {
                image.Source = null;
            }
        }

        // Обработчик клика по карточке выставки


      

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