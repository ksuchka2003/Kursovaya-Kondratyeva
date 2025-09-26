using ArtGallery.Data;
using ArtGallery.Data.Models;
using ArtGallery.Windows.Artist;
using ArtGallery.Windows.Main;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Diagnostics;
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
using Application = ArtGallery.Data.Application;


namespace ArtGallery.Windows
{
    /// <summary>
    /// Логика взаимодействия для ArtistProfile.xaml
    /// </summary>
    public partial class ArtistProfileWindow : Window
    {
        private readonly ApplicationDbContext _context;
        private ArtistProfile _artist;
        private int _artistUserId;

        public ArtistProfileWindow(int artistUserId)
        {
            InitializeComponent();
            _context = new ApplicationDbContext();
            _artistUserId = artistUserId;
            Loaded += ArtistProfileWindow_Loaded;
            Application.ArtistUpdated += Application_ArtistUpdated;
        }

        private async void Application_ArtistUpdated(object sender, int artistId)
        {
            // Проверяем, что обновлен именно текущий художник
            if (_artist != null && _artist.ArtistId == artistId)
            {
                await Dispatcher.Invoke(async () =>
                {
                    await ReloadAllData();
                });
            }
        }

        private async void ArtistProfileWindow_Loaded(object sender, RoutedEventArgs e)
        {
            try
            {
                await ReloadAllData();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки данных художника: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async Task ReloadAllData()
        {
            try
            {
                _context.ChangeTracker.Clear();
                await LoadArtistData();
                await LoadArtistArtworks();
                UpdateArtistInfo();
                LoadArtistAvatar();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка обновления данных: {ex.Message}",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async Task LoadArtistData()
        {
            _artist = await _context.ArtistProfiles
                .Include(a => a.User)
                .FirstOrDefaultAsync(a => a.UserId == _artistUserId);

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

            ArtistNameText.Text = _artist.FullName;
            PseudonymText.Text = !string.IsNullOrEmpty(_artist.Pseudonym) ? $"({_artist.Pseudonym})" : "";

            if (_artist.BirthYear.HasValue && _artist.DeathYear.HasValue)
            {
                YearsText.Text = $"{_artist.BirthYear} - {_artist.DeathYear}";
            }
            else if (_artist.BirthYear.HasValue)
            {
                YearsText.Text = $"род. {_artist.BirthYear}";
            }

            NationalityText.Text = !string.IsNullOrEmpty(_artist.Nationality) ? $"Национальность: {_artist.Nationality}" : "";
            StyleText.Text = !string.IsNullOrEmpty(_artist.PaintingStyle) ? $"Стиль: {_artist.PaintingStyle}" : "";
            BioText.Text = !string.IsNullOrEmpty(_artist.Bio) ? _artist.Bio : "Биография не указана";
        }

        private async void ArtworkBlock_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (sender is FrameworkElement element && element.DataContext is Artwork artwork)
            {
                var editWindow = new AddArtworkWindow(true, artwork.ArtworkId);
                if (editWindow.ShowDialog() == true)
                {
                    await ReloadAllData();
                }
            }
        }

        private async void AddArtworkButton_Click(object sender, RoutedEventArgs e)
        {
            var addWindow = new AddArtworkWindow();
            if (addWindow.ShowDialog() == true)
            {
                await ReloadAllData();
            }
        }

        // Остальные методы без изменений...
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
                @"C:\Users\Владимир\Desktop\Kursovaya Kondratyeva\ArtGallery\Pictures\Content\" + fileName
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

        private void EditProfileButton_Click(object sender, RoutedEventArgs e)
        {
            var editWindow = new EditArtistProfileWindow();
            editWindow.Owner = this;
            if (editWindow.ShowDialog() == true)
            {
                // Данные обновляются через событие, поэтому не нужно явно вызывать ReloadAllData()
            }
        }

        private void StatsButton_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show("Функция статистики в разработке", "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void VisibilityButton_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show("Функция настройки видимости в разработке", "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void ExportButton_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show("Функция экспорта в разработке", "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void OpenArtworkDetails(Artwork artwork)
        {
            var artworkWindow = new ArtworkDetailWindow(artwork.ArtworkId);
            artworkWindow.Show();
        }

        private void Window_Closed(object sender, EventArgs e)
        {
            Application.ArtistUpdated -= Application_ArtistUpdated;
        }
    }
}
