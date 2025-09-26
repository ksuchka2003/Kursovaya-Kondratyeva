using ArtGallery.Data;
using ArtGallery.Data.Models;
using ArtGallery.Windows.Main;
using Microsoft.EntityFrameworkCore;
using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace ArtGallery.Windows
{
    public partial class ArtistProfileDetailWindow : Window
    {
        private readonly ApplicationDbContext _context;
        private ArtistProfile _artist;

        public ArtistProfileDetailWindow(int artistId)
        {
            InitializeComponent();
            _context = new ApplicationDbContext();
            ArtistId = artistId;
            Loaded += ArtistProfileDetailWindow_Loaded;
        }

        public int ArtistId { get; }

        private async void ArtistProfileDetailWindow_Loaded(object sender, RoutedEventArgs e)
        {
            try
            {
                await LoadArtistData();
                await LoadArtistArtworks();
                UpdateArtistInfo();
                LoadArtistAvatar();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки данных художника: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                Close();
            }
        }

        private async Task LoadArtistData()
        {
            _artist = await _context.ArtistProfiles
                .Include(a => a.User)
                .FirstOrDefaultAsync(a => a.ArtistId == ArtistId);

            if (_artist == null)
            {
                MessageBox.Show("Художник не найден", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                Close();
            }
        }

        private void LoadArtistAvatar()
        {
            if (_artist == null) return;
            SetImageSource(ArtistAvatarImage, _artist.PhotoUrl);
        }

        private async Task LoadArtistArtworks()
        {
            if (_artist == null) return;

            var artworks = await _context.Artworks
                .Include(a => a.Artist)
                .Include(a => a.Style)
                .Include(a => a.Genre)
                .Include(a => a.Technique)
                .Where(a => a.ArtistId == _artist.ArtistId && a.ImageUrl != null && a.ImageUrl != "")
                .OrderByDescending(a => a.CreatedAt)
                .ToListAsync();

            ArtworksItemsControl.ItemsSource = artworks;
            NoArtworksText.Visibility = artworks.Any() ? Visibility.Collapsed : Visibility.Visible;
        }

        private void UpdateArtistInfo()
        {
            if (_artist == null) return;

            // Основная информация
            ArtistNameText.Text = _artist.FullName;
            PseudonymText.Text = !string.IsNullOrEmpty(_artist.Pseudonym) ? $"({_artist.Pseudonym})" : "";

            // Годы жизни
            if (_artist.BirthYear.HasValue && _artist.DeathYear.HasValue)
            {
                YearsText.Text = $"{_artist.BirthYear} - {_artist.DeathYear}";
            }
            else if (_artist.BirthYear.HasValue)
            {
                YearsText.Text = $"род. {_artist.BirthYear}";
            }
            else
            {
                YearsText.Text = "Годы жизни не указаны";
            }

            NationalityText.Text = !string.IsNullOrEmpty(_artist.Nationality) ?
                $"Национальность: {_artist.Nationality}" : "Национальность не указана";

            StyleText.Text = !string.IsNullOrEmpty(_artist.PaintingStyle) ?
                $"Стиль: {_artist.PaintingStyle}" : "Стиль не указан";

            StatusText.Text = !string.IsNullOrEmpty(_artist.Status) ?
                $"Статус: {_artist.Status}" : "Статус не указан";

            BioText.Text = !string.IsNullOrEmpty(_artist.Bio) ?
                _artist.Bio : "Биография не указана";

            // Детальная информация
            EducationText.Text = !string.IsNullOrEmpty(_artist.Education) ?
                _artist.Education : "Образование не указано";

            TechniquesText.Text = !string.IsNullOrEmpty(_artist.Techniques) ?
                _artist.Techniques : "Техники не указаны";

            // Статус профиля
            ApprovalStatusText.Text = _artist.ApprovedAt.HasValue ?
                "✅ Одобрен" : "⏳ Ожидает модерации";

            ApprovalDateText.Text = _artist.ApprovedAt.HasValue ?
                _artist.ApprovedAt.Value.ToString("dd.MM.yyyy") : "";

            CreatedAtText.Text = _artist.CreatedAt.ToString("dd.MM.yyyy HH:mm");
        }

        private void ArtworkBlock_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (sender is FrameworkElement element && element.DataContext is Artwork artwork)
            {
                var detailWindow = new ArtworkDetailWindow(artwork.ArtworkId);
                detailWindow.Show();
            }
        }

        private void ArtworkImage_Loaded(object sender, RoutedEventArgs e)
        {
            if (sender is Image image && image.DataContext is Artwork artwork)
            {
                SetImageSource(image, artwork.ImageUrl);

                var border = FindVisualParent<Border>(image);
                if (border != null)
                {
                    var pricePanel = FindVisualChild<StackPanel>(border, "PricePanel");
                    if (pricePanel != null)
                    {
                        pricePanel.Visibility = (artwork.IsForSale == true && artwork.Price > 0)
                            ? Visibility.Visible : Visibility.Collapsed;
                    }
                }
            }
        }

        #region Вспомогательные методы для работы с изображениями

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
            string fileName = Path.GetFileName(imagePath);
            if (File.Exists(imagePath)) return imagePath;

            string projectRoot = Directory.GetParent(AppDomain.CurrentDomain.BaseDirectory).Parent.Parent.Parent.FullName;

            string[] possiblePaths =
            {
                Path.Combine(projectRoot, "Pictures", "Content", fileName),
                Path.Combine(projectRoot, "Pictures", "Artist", fileName),
                Path.Combine(projectRoot, "Pictures", "Avatars", fileName),
                Path.Combine("Pictures", "Content", fileName),
                @"C:\Users\kseni\Desktop\Kursovaya\ArtGallery\Pictures\Content\" + fileName
            };

            foreach (var path in possiblePaths)
            {
                if (File.Exists(path)) return path;
            }

            return imagePath;
        }

        private void SetDefaultImage(Image image)
        {
            string[] defaultPaths =
            {
                Path.Combine("Pictures", "Системки", "default.png"),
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

        private T FindVisualChild<T>(DependencyObject parent, string childName) where T : DependencyObject
        {
            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
            {
                var child = VisualTreeHelper.GetChild(parent, i);
                if (child is T result && (result as FrameworkElement)?.Name == childName)
                    return result;

                var descendant = FindVisualChild<T>(child, childName);
                if (descendant != null) return descendant;
            }
            return null;
        }

        private T FindVisualParent<T>(DependencyObject child) where T : DependencyObject
        {
            DependencyObject parent = VisualTreeHelper.GetParent(child);
            while (parent != null && !(parent is T))
                parent = VisualTreeHelper.GetParent(parent);
            return parent as T;
        }

        #endregion

        protected override void OnClosed(EventArgs e)
        {
            _context?.Dispose();
            base.OnClosed(e);
        }
    }
}