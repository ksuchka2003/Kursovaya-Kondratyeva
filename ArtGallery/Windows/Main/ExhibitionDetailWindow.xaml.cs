using ArtGallery.Data;
using ArtGallery.Data.Models;
using ArtGallery.Windows.UserWindows;
using Microsoft.EntityFrameworkCore;
using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media.Imaging;
using Application = ArtGallery.Data.Application;

namespace ArtGallery.Windows.Main
{
    public partial class ExhibitionDetailWindow : Window
    {
        private readonly ApplicationDbContext _context;
        private Exhibition _exhibition;

        public ExhibitionDetailWindow(int exhibitionId)
        {
            InitializeComponent();
            _context = new ApplicationDbContext();
            Loaded += ExhibitionDetailWindow_Loaded;
            ExhibitionId = exhibitionId;
        }

        public int ExhibitionId { get; }

        private async void ExhibitionDetailWindow_Loaded(object sender, RoutedEventArgs e)
        {
            try
            {
                await LoadExhibitionData();
                UpdateExhibitionInfo();
                UpdateTicketButtonVisibility();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки данных выставки: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async Task LoadExhibitionData()
        {
            _exhibition = await _context.Exhibitions
                .Include(e => e.Expert)
                .Include(e => e.ExhibitionArtworks)
                    .ThenInclude(ea => ea.Artwork)
                        .ThenInclude(a => a.Artist)
                .FirstOrDefaultAsync(e => e.ExhibitionId == ExhibitionId);

            if (_exhibition == null)
            {
                MessageBox.Show("Выставка не найдена", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                Close();
            }
        }

        private void UpdateExhibitionInfo()
        {
            if (_exhibition == null) return;

            // Основная информация
            TitleText.Text = _exhibition.Title;
            ExpertText.Text = _exhibition.Expert?.FullName ?? "Неизвестный организатор";

            // Даты проведения
            DatesText.Text = $"{_exhibition.StartDate:dd.MM.yyyy} - {_exhibition.EndDate:dd.MM.yyyy}";

            // Место проведения
            LocationText.Text = !string.IsNullOrEmpty(_exhibition.Location)
                ? _exhibition.Location
                : "Место не указано";

            VirtualText.Text = _exhibition.IsVirtual == true ? "Виртуальная выставка" : "Очная выставка";

            // Цена билетов
            if (_exhibition.TicketPrice.HasValue && _exhibition.TicketPrice > 0)
            {
                BuyTicketButton.Content = $"КУПИТЬ БИЛЕТ - {_exhibition.TicketPrice.Value}₽";
            }
            else
            {
                BuyTicketButton.Content = "ПОЛУЧИТЬ БЕСПЛАТНЫЙ БИЛЕТ";
            }

            // Максимальное количество посетителей
            if (_exhibition.MaxVisitors.HasValue)
            {
                MaxVisitorsText.Text = $"До {_exhibition.MaxVisitors} посетителей";
            }
            else
            {
                MaxVisitorsText.Text = "Без ограничений по посетителям";
            }

            // Статус публикации
            PublishedStatusText.Text = _exhibition.IsPublished == true
                ? "✅ Опубликована"
                : "⏳ Черновик";

            // Описания
            ShortDescriptionText.Text = !string.IsNullOrEmpty(_exhibition.ShortDescription)
                ? _exhibition.ShortDescription
                : "Краткое описание отсутствует";

            DescriptionText.Text = !string.IsNullOrEmpty(_exhibition.Description)
                ? _exhibition.Description
                : "Описание отсутствует";

            // Информация об организаторе
            if (_exhibition.Expert != null)
            {
                ExpertNameText.Text = _exhibition.Expert.FullName;
                
                ExpertSpecializationText.Text = !string.IsNullOrEmpty(_exhibition.Expert.Specialization)
                    ? $"Специализация: {_exhibition.Expert.Specialization}"
                    : "";
                
                ExpertExperienceText.Text = _exhibition.Expert.ExperienceYears.HasValue
                    ? $"Опыт: {_exhibition.Expert.ExperienceYears} лет"
                    : "";
                
                ExpertBioText.Text = !string.IsNullOrEmpty(_exhibition.Expert.Bio)
                    ? _exhibition.Expert.Bio
                    : "Биография отсутствует";

                // Загрузка изображения организатора
                SetImageSource(ExpertImage, _exhibition.Expert.PhotoUrl);
            }

            // Загрузка изображения выставки
            SetImageSource(CoverImage, _exhibition.CoverImageUrl);

            // Загрузка экспонатов
            LoadExhibitionArtworks();
        }

        private void LoadExhibitionArtworks()
        {
            if (_exhibition?.ExhibitionArtworks == null || !_exhibition.ExhibitionArtworks.Any())
            {
                NoArtworksText.Visibility = Visibility.Visible;
                ArtworksItemsControl.Visibility = Visibility.Collapsed;
                return;
            }

            var artworks = _exhibition.ExhibitionArtworks
                .Where(ea => ea.Artwork != null)
                .Select(ea => ea.Artwork)
                .ToList();

            ArtworksItemsControl.ItemsSource = artworks;
            NoArtworksText.Visibility = Visibility.Collapsed;
            ArtworksItemsControl.Visibility = Visibility.Visible;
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
                        bitmap.DecodePixelWidth = 100;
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
                            bitmap.DecodePixelWidth = 100;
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

        private void BuyTicketButton_Click(object sender, RoutedEventArgs e)
        {
            if (_exhibition == null) return;

            // Проверяем, не завершилась ли выставка
            var today = DateOnly.FromDateTime(DateTime.Today);
            if (today > _exhibition.EndDate)
            {
                MessageBox.Show("Эта выставка уже завершилась", "Информация",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            // Проверяем, не началась ли выставка
            if (today < _exhibition.StartDate)
            {
                MessageBox.Show("Эта выставка еще не началась", "Информация",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            // Открываем форму покупки билетов
            var ticketWindow = new TicketPurchaseWindow(_exhibition.ExhibitionId);
            ticketWindow.Owner = this;
            ticketWindow.ShowDialog();

            // Обновляем статистику пользователя после покупки
            if (ticketWindow.PurchaseCompleted)
            {
                MessageBox.Show("Билет успешно приобретен!", "Успех",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        private void UpdateTicketButtonVisibility()
        {
            // Показываем кнопку только если:
            // 1. Выставка опубликована
            // 2. Текущая дата в рамках проведения выставки
            // 3. Пользователь авторизован
            // 4. Выставка еще не завершилась

            var today = DateOnly.FromDateTime(DateTime.Today);
            var isExhibitionActive = _exhibition.IsPublished == true &&
                                   today >= _exhibition.StartDate &&
                                   today <= _exhibition.EndDate;

            BuyTicketButton.Visibility = isExhibitionActive && Application.IsUserLoggedIn
                ? Visibility.Visible
                : Visibility.Collapsed;
        }

        private void ArtworkBlock_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (sender is FrameworkElement element && element.DataContext is Artwork artwork)
            {
                var artworkWindow = new ArtworkDetailWindow(artwork.ArtworkId);
                artworkWindow.Show();
            }
        }

        private void ExpertCard_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            var expertProfileWindow = new ExpertProfileDetailWindow(_exhibition.ExpertId);
            expertProfileWindow.Show();
        }
    }
}