using ArtGallery.Data;
using ArtGallery.Data.Models;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Media;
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

namespace ArtGallery.Windows.Main
{
    public partial class ArtworkDetailWindow : Window
    {
        private readonly ApplicationDbContext _context;
        private Artwork _artwork;
        private bool _viewCountIncremented = false;
        private bool _isFavorite = false;
        private bool _isInCart = false;

        public ArtworkDetailWindow(int artworkId)
        {
            InitializeComponent();
            _context = new ApplicationDbContext();
            ArtworkId = artworkId;
            Loaded += ArtworkDetailWindow_Loaded;
        }

        public int ArtworkId { get; }

        private async void ArtworkDetailWindow_Loaded(object sender, RoutedEventArgs e)
        {
            if (_viewCountIncremented) return;

            try
            {
                await CheckDatabaseDateTimeConfiguration();
                await LoadArtworkData();

                if (!_viewCountIncremented)
                {
                    //await IncrementViewCount();
                    _viewCountIncremented = true;
                }

                UpdateArtworkInfo();

                // Проверяем, добавлена ли картина в избранное и корзину
                if (Application.CurrentUser != null)
                {
                    await CheckIfFavorite();
                    await CheckIfInCart(); // Новая проверка
                    UpdateFavoriteButton();
                    UpdateCartButton(); // Новая функция обновления кнопки корзины
                }
                else
                {
                    // Скрываем кнопки, если пользователь не авторизован
                    FavoriteButton.Visibility = Visibility.Collapsed;
                    AddToCartButton.Visibility = Visibility.Collapsed;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки данных картины: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async Task CheckIfInCart()
        {
            if (Application.CurrentUser == null || _artwork == null) return;

            _isInCart = await _context.CartItems
                .AnyAsync(ci => ci.UserId == Application.CurrentUser.UserId &&
                               ci.ArtworkId == _artwork.ArtworkId);
        }

        private void UpdateCartButton()
        {
            if (_artwork?.IsForSale != true || _artwork?.IsSold == true)
            {
                AddToCartButton.Visibility = Visibility.Collapsed;
                return;
            }

            AddToCartButton.Visibility = Visibility.Visible;

            if (_isInCart)
            {
                // Уже в корзине
                var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FF9800"));
                CartIcon.Fill = brush;
                CartIcon.Stroke = brush;
                CartText.Text = "В корзине";
                CartText.Foreground = brush;
                AddToCartButton.ToolTip = "Перейти в корзину";
            }
            else
            {
                // Не в корзине
                CartIcon.Fill = Brushes.Green;
                CartIcon.Stroke = Brushes.DarkGreen;
                CartText.Text = "В корзину";
                CartText.Foreground = Brushes.Green;
                AddToCartButton.ToolTip = "Добавить в корзину";
            }
        }

        private async Task CheckIfFavorite()
        {
            if (Application.CurrentUser == null || _artwork == null) return;

            _isFavorite = await _context.Favorites
                .AnyAsync(f => f.UserId == Application.CurrentUser.UserId && f.ArtworkId == _artwork.ArtworkId);
        }

        private async void AddToCartButton_Click(object sender, RoutedEventArgs e)
        {
            if (Application.CurrentUser == null)
            {
                MessageBox.Show("Для добавления в корзину необходимо авторизоваться", "Информация",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            if (_artwork?.IsSold == true)
            {
                MessageBox.Show("Эта картина уже продана", "Информация",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            if (_artwork?.IsForSale != true)
            {
                MessageBox.Show("Эта картина не доступна для покупки", "Информация",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            try
            {
                if (_isInCart)
                {
                    // Переход в корзину
                    //var cartWindow = new CartWindow();
                    //cartWindow.Show();
                    //this.Close(); // или просто открываем корзину без закрытия этого окна
                }
                else
                {
                    // Добавляем в корзину
                    var cartItem = new CartItem
                    {
                        UserId = Application.CurrentUser.UserId,
                        ArtworkId = _artwork.ArtworkId,
                        AddedAt = DateTime.UtcNow
                    };

                    _context.CartItems.Add(cartItem);
                    await _context.SaveChangesAsync();

                    _isInCart = true;
                    UpdateCartButton();

                    MessageBox.Show("Картина добавлена в корзину", "Успех",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (DbUpdateException dbEx)
            {
                MessageBox.Show($"Ошибка добавления в корзину: {dbEx.InnerException?.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void UpdateFavoriteButton()
        {
            if (_isFavorite)
            {
                // Уже в избранном
                var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FF4081"));
                FavoriteIcon.Fill = brush;
                FavoriteIcon.Stroke = brush;
                FavoriteText.Text = "В избранном";
                FavoriteText.Foreground = brush;
                FavoriteButton.ToolTip = "Удалить из избранного";
            }
            else
            {
                // Не в избранном
                FavoriteIcon.Fill = Brushes.Gray;
                FavoriteIcon.Stroke = Brushes.DarkGray;
                FavoriteText.Text = "В избранное";
                FavoriteText.Foreground = Brushes.Gray;
                FavoriteButton.ToolTip = "Добавить в избранное";
            }
        }

        private async void FavoriteButton_Click(object sender, RoutedEventArgs e)
        {
            if (Application.CurrentUser == null)
            {
                MessageBox.Show("Для добавления в избранное необходимо авторизоваться", "Информация",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            try
            {
                if (_isFavorite)
                {
                    // Удаляем из избранного
                    var favorite = await _context.Favorites
                        .FirstOrDefaultAsync(f => f.UserId == Application.CurrentUser.UserId && f.ArtworkId == _artwork.ArtworkId);

                    if (favorite != null)
                    {
                        _context.Favorites.Remove(favorite);
                        await _context.SaveChangesAsync();

                        _isFavorite = false;
                        UpdateFavoriteButton();

                        MessageBox.Show("Картина удалена из избранного", "Успех",
                            MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                }
                else
                {
                    // Добавляем в избранное
                    var favorite = new Favorite
                    {
                        UserId = Application.CurrentUser.UserId,
                        ArtworkId = _artwork.ArtworkId,
                        CreatedAt = DateTime.UtcNow.ToLocalTime()
                    };

                    // Диагностика: выводим информацию о создаваемом объекте
                    Console.WriteLine($"Creating Favorite: UserId={favorite.UserId}, ArtworkId={favorite.ArtworkId}, CreatedAt={favorite.CreatedAt:yyyy-MM-dd HH:mm:ss}");

                    _context.Favorites.Add(favorite);

                    try
                    {
                        await _context.SaveChangesAsync();
                        Console.WriteLine("Save successful");

                        _isFavorite = true;
                        UpdateFavoriteButton();

                        MessageBox.Show("Картина добавлена в избранное", "Успех",
                            MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                    catch (DbUpdateException dbEx)
                    {
                        // Детальная диагностика ошибки базы данных
                        Console.WriteLine($"DbUpdateException: {dbEx.Message}");

                        if (dbEx.InnerException != null)
                        {
                            Console.WriteLine($"Inner Exception: {dbEx.InnerException.Message}");
                            MessageBox.Show($"Ошибка базы данных: {dbEx.InnerException.Message}", "Ошибка",
                                MessageBoxButton.OK, MessageBoxImage.Error);
                        }

                        // Откатываем изменения
                        _context.Entry(favorite).State = EntityState.Detached;
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"General Exception: {ex.Message}");
                MessageBox.Show($"Ошибка при работе с избранным: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // Остальные методы остаются без изменений
        private async Task LoadArtworkData()
        {
            _artwork = await _context.Artworks
                .Include(a => a.Artist)
                .Include(a => a.Style)
                .Include(a => a.Genre)
                .Include(a => a.Technique)
                .FirstOrDefaultAsync(a => a.ArtworkId == ArtworkId);

            if (_artwork == null)
            {
                MessageBox.Show("Картина не найдена", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                Close();
            }
        }

        private async Task CheckDatabaseDateTimeConfiguration()
        {
            try
            {
                // Проверяем текущее время сервера базы данных
                var serverTime = await _context.Database.SqlQueryRaw<DateTime>("SELECT GETUTCDATE()").FirstOrDefaultAsync();
                Console.WriteLine($"Database Server UTC Time: {serverTime:yyyy-MM-dd HH:mm:ss}");

                // Проверяем настройки временной зоны
                var timeZone = await _context.Database.SqlQueryRaw<string>("SELECT CURRENT_TIMEZONE()").FirstOrDefaultAsync();
                Console.WriteLine($"Database Time Zone: {timeZone}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error checking database configuration: {ex.Message}");
            }
        }

        private void UpdateArtworkInfo()
        {
            if (_artwork == null) return;

            // Основная информация
            TitleText.Text = _artwork.Title;
            ArtistText.Text = _artwork.Artist?.FullName ?? "Неизвестный художник";

            // Размеры
            if (_artwork.WidthCm.HasValue && _artwork.HeightCm.HasValue)
            {
                DimensionsText.Text = $"{_artwork.WidthCm} × {_artwork.HeightCm} см";
            }
            else
            {
                DimensionsText.Text = "Не указаны";
            }

            // Стиль, жанр, техника
            StyleText.Text = _artwork.Style?.StyleName ?? "Не указан";
            GenreText.Text = _artwork.Genre?.GenreName ?? "Не указан";
            YearText.Text = _artwork.CreationYear?.ToString() ?? "Не указан";
            TechniqueText.Text = _artwork.Technique?.TechniqueName ?? "Не указана";

            // Количество просмотров
            ViewCountText.Text = _artwork.ViewCount?.ToString() ?? "0";

            // Описание
            DescriptionText.Text = !string.IsNullOrEmpty(_artwork.Description)
                ? _artwork.Description
                : "Описание отсутствует";

            // Цена
            if (_artwork.IsForSale == true && _artwork.Price.HasValue)
            {
                PriceBorder.Visibility = Visibility.Visible;
                NoPriceBorder.Visibility = Visibility.Collapsed;
                PriceText.Text = $"{_artwork.Price.Value}₽";
            }
            else
            {
                PriceBorder.Visibility = Visibility.Collapsed;
                NoPriceBorder.Visibility = Visibility.Visible;
            }

            // Информация о художнике
            if (_artwork.Artist != null)
            {
                ArtistNameText.Text = _artwork.Artist.FullName;

                if (_artwork.Artist.BirthYear.HasValue && _artwork.Artist.DeathYear.HasValue)
                {
                    ArtistDatesText.Text = $"{_artwork.Artist.BirthYear} - {_artwork.Artist.DeathYear}";
                }
                else if (_artwork.Artist.BirthYear.HasValue)
                {
                    ArtistDatesText.Text = $"род. {_artwork.Artist.BirthYear}";
                }

                ArtistBioText.Text = !string.IsNullOrEmpty(_artwork.Artist.Bio)
                    ? _artwork.Artist.Bio
                    : "Биография отсутствует";

                // Загрузка изображения художника
                SetImageSource(ArtistImage, _artwork.Artist.PhotoUrl);
            }

            // Загрузка изображения картины
            SetImageSource(PaintingImage, _artwork.ImageUrl);
        }

        private void SetImageSource(System.Windows.Controls.Image image, string imagePath)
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

            if (File.Exists(imagePath))
                return imagePath;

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
                if (File.Exists(path))
                    return path;
            }

            return imagePath;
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

        protected override void OnClosed(EventArgs e)
        {
            _context?.Dispose();
            base.OnClosed(e);
        }

        private void ArtistCard_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            var artistProfileWindow = new ArtistProfileDetailWindow(_artwork.ArtistId);
            artistProfileWindow.Show();
        }
    }
}