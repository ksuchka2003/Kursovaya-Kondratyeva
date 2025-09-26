using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.EntityFrameworkCore;
using ArtGallery.Data;
using ArtGallery.Data.Models;
using ArtGallery.Windows.Admin;
using ArtGallery.Windows.ArtHistorian;
using ArtGallery.Windows.Artist;
using ArtGallery.Windows.Main;
using Application = ArtGallery.Data.Application;
using ArtGallery.Windows.UserWindows;
using ArtGallery.Windows.User;

namespace ArtGallery.Windows.User
{
    public partial class UserProfile : Window
    {
        private readonly ApplicationDbContext _context;
        public ArtGallery.Data.Models.User UpdatedUser { get; private set; }
        private List<CartItem> _cartItems;

        public UserProfile()
        {
            InitializeComponent();
            _context = new ApplicationDbContext();
            _cartItems = new List<CartItem>();

            Application.UserUpdated += Application_UserUpdated;
            if (Application.CurrentUser?.RoleId != 4)
            {
                createBtn.Visibility = Visibility.Collapsed;
                viewApplications.Visibility = Visibility.Collapsed;
            }
            Closed += UserProfile_Closed;
            Loaded += UserProfile_Loaded;
        }

        private void Application_UserUpdated(object sender, EventArgs e)
        {
            Dispatcher.Invoke(() =>
            {
                UpdateUserInfo();
                UpdateAvatarDisplay();
            });
        }

        private void UserProfile_Closed(object sender, EventArgs e)
        {
            Application.UserUpdated -= Application_UserUpdated;
        }

        private void UpdateUserInfo()
        {
            if (Application.CurrentUser != null)
            {
                UserNameText.Text = Application.CurrentUser.Username;
            }
        }

        private void UpdateAvatarDisplay()
        {
            UserAvatarImage.Source = Application.CurrentUserAvatar;
        }

        private async void UserProfile_Loaded(object sender, RoutedEventArgs e)
        {
            try
            {
                if (Application.CurrentUser == null)
                {
                    MessageBox.Show("Пользователь не авторизован", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                    Close();
                    return;
                }

                // Последовательная загрузка с явным ожиданием
                await LoadUserData();
                await UpdateUserInterface(); // ← Сделаем асинхронным
                await LoadCartItems();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки данных: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async Task LoadCartItems()
        {
            try
            {
                _cartItems = await _context.CartItems
                    .AsNoTracking()
                    .Include(ci => ci.Artwork)
                        .ThenInclude(a => a.Artist)
                    .Where(ci => ci.UserId == Application.CurrentUser.UserId)
                    .OrderByDescending(ci => ci.AddedAt)
                    .ToListAsync();

                // Сбрасываем выбор при загрузке
                foreach (var item in _cartItems)
                {
                    item.IsSelected = false; // Исправлено на IsSelected
                }

                CartItemsControl.ItemsSource = null; // Сначала сбрасываем
                CartItemsControl.ItemsSource = _cartItems; // Затем устанавливаем заново

                UpdateCartSummary();
                UpdateCheckoutButtonState();
                NoCartItemsText.Visibility = _cartItems.Count == 0 ?
                    Visibility.Visible : Visibility.Collapsed;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки корзины: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }


        private void SelectAll_Click(object sender, RoutedEventArgs e)
        {
            foreach (var item in _cartItems)
            {
                item.IsSelected = true;
            }
            CartItemsControl.Items.Refresh();
            UpdateCartSummary();
            UpdateCheckoutButtonState();
        }

        private void DeselectAll_Click(object sender, RoutedEventArgs e)
        {
            foreach (var item in _cartItems)
            {
                item.IsSelected = false;
            }
            CartItemsControl.Items.Refresh();
            UpdateCartSummary();
            UpdateCheckoutButtonState();
        }

        private void UpdateCartSummary()
        {
            decimal total = 0;
            int selectedCount = 0;

            foreach (var item in _cartItems)
            {
                if (item.IsSelected && item.Artwork?.IsForSale == true && item.Artwork.Price.HasValue)
                {
                    total += item.Artwork.Price.Value;
                    selectedCount++;
                }
            }

            TotalPriceText.Text = $"{total}₽";
            SelectedItemsCountText.Text = $"Выбрано: {selectedCount}";
        }

        private async void RemoveCartItem_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.DataContext is CartItem cartItem)
            {
                try
                {
                    var result = MessageBox.Show("Удалить товар из корзины?", "Подтверждение",
                        MessageBoxButton.YesNo, MessageBoxImage.Question);

                    if (result == MessageBoxResult.Yes)
                    {
                        var cartItem1 = await _context.CartItems.FindAsync(cartItem.CartItemId);
                        if (cartItem != null)
                        {
                            _context.CartItems.Remove(cartItem);
                            await _context.SaveChangesAsync();

                            // Обновляем список
                            await LoadCartItems();

                            MessageBox.Show("Товар удален из корзины", "Успех",
                                MessageBoxButton.OK, MessageBoxImage.Information);
                        }
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка при удалении из корзины: {ex.Message}", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private async void BuyCartItem_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.DataContext is CartItem cartItem)
            {
                try
                {
                    var cartItem1 = _cartItems.FirstOrDefault(ci => ci.CartItemId == cartItem.CartItemId);
                    if (cartItem?.Artwork != null)
                    {
                        if (cartItem.Artwork.IsSold == true)
                        {
                            MessageBox.Show("Эта картина уже продана", "Информация",
                                MessageBoxButton.OK, MessageBoxImage.Information);
                            return;
                        }

                        if (cartItem.Artwork.IsForSale != true)
                        {
                            MessageBox.Show("Эта картина не доступна для покупки", "Информация",
                                MessageBoxButton.OK, MessageBoxImage.Information);
                            return;
                        }

                        //// Здесь можно открыть окно оформления покупки
                        //var purchaseWindow = new PurchaseWindow(cartItem.Artwork.ArtworkId);
                        //if (purchaseWindow.ShowDialog() == true)
                        //{
                        //    // После успешной покупки удаляем из корзины
                        //    _context.CartItems.Remove(cartItem);
                        //    await _context.SaveChangesAsync();
                        //    await LoadCartItems();
                        //}
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка при оформлении покупки: {ex.Message}", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void CartItemCheckBox_Checked(object sender, RoutedEventArgs e)
        {
            if (sender is CheckBox checkBox && checkBox.DataContext is CartItem cartItem)
            {
                cartItem.IsSelected = true;
                UpdateCartSummary();
                UpdateCheckoutButtonState();
            }
        }

        private void CartItemCheckBox_Unchecked(object sender, RoutedEventArgs e)
        {
            if (sender is CheckBox checkBox && checkBox.DataContext is CartItem cartItem)
            {
                cartItem.IsSelected = false;
                UpdateCartSummary();
                UpdateCheckoutButtonState();
            }
        }




        private void UpdateCheckoutButtonState()
        {
            bool hasSelectedItems = _cartItems.Any(ci => ci.IsSelected);
            CheckoutButton.IsEnabled = hasSelectedItems;
            CheckoutButton.Opacity = hasSelectedItems ? 1.0 : 0.5;
        }

        private async void CheckoutButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var selectedItems = _cartItems.Where(ci => ci.IsSelected).ToList();

                if (!selectedItems.Any())
                {
                    MessageBox.Show("Выберите хотя бы один товар для оформления заказа", "Внимание",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                // Проверяем доступность выбранных товаров
                var unavailableItems = selectedItems
                    .Where(ci => ci.Artwork?.IsForSale != true || ci.Artwork?.IsSold == true)
                    .ToList();

                if (unavailableItems.Any())
                {
                    MessageBox.Show("Некоторые выбранные товары больше не доступны для покупки", "Внимание",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                // Открываем окно оформления заказа только с выбранными товарами
                var artworkIds = selectedItems.Select(ci => ci.Artwork.ArtworkId).ToList();
                var checkoutWindow = new PurchaseWindow(artworkIds);

                if (checkoutWindow.ShowDialog() == true)
                {
                    // После успешного оформления удаляем только выбранные товары из корзины
                    var selectedItemIds = selectedItems.Select(ci => ci.CartItemId).ToList();
                    var itemsToRemove = _context.CartItems
                        .Where(ci => selectedItemIds.Contains(ci.CartItemId))
                        .ToList();

                    _context.CartItems.RemoveRange(itemsToRemove);
                    await _context.SaveChangesAsync();
                    await LoadCartItems();

                    MessageBox.Show("Заказ успешно оформлен!", "Успех",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при оформлении заказа: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }


        private async Task LoadUserData()
        {
            var freshUser = await _context.Users
                .Include(u => u.Role)
                .Include(u => u.ArtistProfile)
                .Include(u => u.ExpertProfile)
                .FirstOrDefaultAsync(u => u.UserId == Application.CurrentUser.UserId);

            if (freshUser != null)
            {
                Application.CurrentUser = freshUser;
                Application.LoadUserAvatar();
            }
        }

        private async Task UpdateUserInterface()
        {
            var user = Application.CurrentUser;

            UserNameText.Text = user.Username;
            UserTypeText.Text = GetUserTypeString(user.RoleId);

            await UpdateFavoritesCount();
            OrdersCountText.Text = user.OrdersCount.ToString();
            TicketsCountText.Text = user.TicketsCount.ToString();

            UserAvatarImage.Source = Application.CurrentUserAvatar;

            await LoadFavoriteArtworks();
            await LoadUserTickets();
            await LoadCartItems();

            CheckEmptyLists();
        }

        private string GetUserTypeString(int roleId)
        {
            return roleId switch
            {
                1 => "Обычный пользователь",
                2 => "Художник",
                3 => "Искусствовед",
                _ => "Пользователь"
            };
        }

        private void CheckEmptyLists()
        {
            NoFavoritesText.Visibility = FavoritesItemsControl.Items.Count == 0 ?
                Visibility.Visible : Visibility.Collapsed;
            NoCartItemsText.Visibility = CartItemsControl.Items.Count == 0 ?
                Visibility.Visible : Visibility.Collapsed;
            NoTicketsText.Visibility = TicketsList.Items.Count == 0 ?
                Visibility.Visible : Visibility.Collapsed;
        }

        private async Task LoadFavoriteArtworks()
        {
            try
            {
                var favorites = await _context.Favorites
                    .Include(f => f.Artwork)
                        .ThenInclude(a => a.Artist)
                    .Where(f => f.UserId == Application.CurrentUser.UserId)
                    .Select(f => f.Artwork)
                    .ToListAsync();

                if (!favorites.Any())
                {
                    NoFavoritesText.Visibility = Visibility.Visible;
                    FavoritesItemsControl.Visibility = Visibility.Collapsed;
                    return;
                }

                NoFavoritesText.Visibility = Visibility.Collapsed;
                FavoritesItemsControl.Visibility = Visibility.Visible;
                FavoritesItemsControl.ItemsSource = favorites;

            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки избранного: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
        //private async Task LoadFavoriteArtworks()
        //{
        //    try
        //    {
        //        var favorites = await _context.Favorites
        //            .Include(f => f.Artwork)
        //                .ThenInclude(a => a.Artist)
        //            .Where(f => f.UserId == Application.CurrentUser.UserId)
        //            .ToListAsync();

        //        if (!favorites.Any())
        //        {
        //            NoFavoritesText.Visibility = Visibility.Visible;
        //            FavoritesItemsControl.Visibility = Visibility.Collapsed;
        //            FavoritesItemsControl.ItemsSource = null;
        //            return;
        //        }

        //        NoFavoritesText.Visibility = Visibility.Collapsed;
        //        FavoritesItemsControl.Visibility = Visibility.Visible;
        //        FavoritesItemsControl.ItemsSource = favorites;
        //    }
        //    catch (Exception ex)
        //    {
        //        MessageBox.Show($"Ошибка загрузки избранного: {ex.Message}", "Ошибка",
        //            MessageBoxButton.OK, MessageBoxImage.Error);
        //    }
        //}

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

            string[] possiblePaths =
            {
                imagePath,
                Path.Combine(Directory.GetParent(AppDomain.CurrentDomain.BaseDirectory).Parent.Parent.Parent.FullName,
                           "Pictures", "Content", fileName),
                Path.Combine(Directory.GetParent(AppDomain.CurrentDomain.BaseDirectory).Parent.Parent.Parent.FullName,
                           "Pictures", "Artworks", fileName),
                @"C:\Users\kseni\Desktop\Kursovaya\ArtGallery\Pictures\Content\" + fileName,
                @"C:\Users\kseni\Desktop\Kursovaya\ArtGallery\Pictures\Artworks\" + fileName
            };

            foreach (var path in possiblePaths)
            {
                if (File.Exists(path))
                {
                    return path;
                }
            }

            return GetDefaultImagePath();
        }


        private Border CreateArtworkBlock(Artwork artwork, int favoriteId)
        {
            var border = new Border
            {
                Width = 250,
                Height = 340,
                Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#2a2a2a")),
                CornerRadius = new CornerRadius(8),
                Margin = new Thickness(10),
                Padding = new Thickness(0),
                Cursor = Cursors.Hand
            };

            var stackPanel = new StackPanel();

            // Изображение
            var imageBorder = new Border
            {
                Height = 200,
                CornerRadius = new CornerRadius(8, 8, 8, 8),
                Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#3a3a3a"))
            };

            var image = new Image
            {
                Stretch = Stretch.UniformToFill,
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Center
            };

            SetArtworkImageSource(image, artwork.ImageUrl);
            imageBorder.Child = image;

            // Информация
            var infoPanel = new StackPanel
            {
                Margin = new Thickness(10),
                VerticalAlignment = VerticalAlignment.Top
            };

            // Название
            var titleText = new TextBlock
            {
                Text = artwork.Title,
                FontWeight = FontWeights.Bold,
                FontSize = 14,
                Foreground = Brushes.White,
                TextWrapping = TextWrapping.Wrap,
                MaxHeight = 40,
                TextTrimming = TextTrimming.CharacterEllipsis,
                Margin = new Thickness(0, 0, 0, 5)
            };

            // Художник
            var artistText = new TextBlock
            {
                Text = artwork.Artist?.FullName ?? "Неизвестный художник",
                FontSize = 12,
                Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#8c6d46")),
                Margin = new Thickness(0, 5, 0, 0)
            };

            // Количество просмотров
            var viewsText = new TextBlock
            {
                Text = $"Просмотров: {artwork.ViewCount ?? 0}",
                FontSize = 11,
                Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#666")),
                Margin = new Thickness(0, 3, 0, 0)
            };

            // Цена (если продается)
            var pricePanel = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Margin = new Thickness(0, 10, 0, 0),
                Visibility = artwork.IsForSale == true ? Visibility.Visible : Visibility.Collapsed
            };

            if (artwork.IsForSale == true && artwork.Price.HasValue)
            {
                var priceText = new TextBlock
                {
                    Text = $"{artwork.Price.Value}₽",
                    FontSize = 16,
                    Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#8c6d46")),
                    FontWeight = FontWeights.Bold
                };

                var saleText = new TextBlock
                {
                    Text = "В продаже",
                    FontSize = 12,
                    Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#888")),
                    Margin = new Thickness(10, 0, 0, 0),
                    VerticalAlignment = VerticalAlignment.Center
                };

                pricePanel.Children.Add(priceText);
                pricePanel.Children.Add(saleText);
            }

            // Год создания
            var yearText = new TextBlock
            {
                Text = artwork.CreationYear.HasValue ? $"Год: {artwork.CreationYear}" : "Год неизвестен",
                FontSize = 12,
                Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#888")),
                Margin = new Thickness(0, 5, 0, 0)
            };

            // Кнопка удаления из избранного
            var removeButton = new Button
            {
                Content = "Удалить из избранного",
                Style = (System.Windows.Style)FindResource("ActionButton"),
                Margin = new Thickness(0, 10, 0, 0),
                Height = 30,
                FontSize = 11
            };

            removeButton.Click += (s, e) => RemoveFromFavorites(favoriteId, border);

            // Добавляем элементы
            infoPanel.Children.Add(titleText);
            infoPanel.Children.Add(artistText);
            infoPanel.Children.Add(viewsText);
            infoPanel.Children.Add(pricePanel);
            infoPanel.Children.Add(yearText);
            infoPanel.Children.Add(removeButton);

            stackPanel.Children.Add(imageBorder);
            stackPanel.Children.Add(infoPanel);
            border.Child = stackPanel;

            // Обработчик клика по картинке
            border.MouseDown += (s, e) =>
            {
                if (e.ChangedButton == MouseButton.Left)
                {
                    // Открываем детали картины
                    OpenArtworkDetails(artwork.ArtworkId);
                }
            };

            return border;
        }

        private void SetArtworkImageSource(Image image, string imagePath)
        {
            try
            {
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



        private string GetDefaultImagePath()
        {
            string[] defaultPaths =
            {
                Path.Combine(Directory.GetParent(AppDomain.CurrentDomain.BaseDirectory).Parent.Parent.Parent.FullName,
                           "Pictures", "Системки", "default.png"),
                @"C:\Users\kseni\Desktop\Kursovaya\ArtGallery\Pictures\Системки\default.png"
            };

            foreach (var path in defaultPaths)
            {
                if (File.Exists(path))
                {
                    return path;
                }
            }

            return null;
        }

        private void SetDefaultImage(Image image)
        {
            try
            {
                string defaultPath = GetDefaultImagePath();
                if (defaultPath != null && File.Exists(defaultPath))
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

        private async void RemoveFromFavorites(int favoriteId, Border artworkBlock)
        {
            try
            {
                var result = MessageBox.Show("Удалить картину из избранного?", "Подтверждение",
                    MessageBoxButton.YesNo, MessageBoxImage.Question);

                if (result == MessageBoxResult.Yes)
                {
                    var favorite = await _context.Favorites.FindAsync(favoriteId);
                    if (favorite != null)
                    {
                        _context.Favorites.Remove(favorite);
                        await _context.SaveChangesAsync();

                        FavoritesItemsControl.Items.Remove(artworkBlock);
                        await UpdateFavoritesCount();
                        
                        if (FavoritesItemsControl.Items.Count == 0)
                        {
                            NoFavoritesText.Visibility = Visibility.Visible;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при удалении из избранного: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async Task UpdateFavoritesCount()
        {
            var count = await _context.Favorites
                .CountAsync(f => f.UserId == Application.CurrentUser.UserId);

            FavoritesCountText.Text = count.ToString();
            Application.CurrentUser.FavoritesCount = count;
        }

        private void OpenArtworkDetails(int artworkId)
        {
            MessageBox.Show($"Открытие деталей картины ID: {artworkId}", "Информация",
                MessageBoxButton.OK, MessageBoxImage.Information);
        }
        //private void OpenArtworkDetails(int artworkId)
        //{
        //    var artworkWindow = new ArtworkDetailWindow(artworkId);
        //    artworkWindow.Owner = this;
        //    artworkWindow.ShowDialog(); // Блокирует выполнение до закрытия окна

        //    // После закрытия окна обновляем избранное
        //    await LoadFavoriteArtworks();
        //    await UpdateFavoritesCount();
        //    CheckEmptyLists();
        //}

        private void EditProfile_Click(object sender, RoutedEventArgs e)
        {
            var editProfile = new EditProfileWindow();
            editProfile.Owner = this;
            editProfile.ShowDialog();
        }

        private void Logout_Click(object sender, RoutedEventArgs e)
        {
            var result = MessageBox.Show("Вы уверены, что хотите выйти?", "Подтверждение выхода",
                MessageBoxButton.YesNo, MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                Application.Logout();
                var mainWindow = new MainGallery();
                mainWindow.Show();
                this.Close();
            }
        }

        private void RemoveCard_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show("Функция удаления карты в разработке", "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void AddCard_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show("Функция добавления карты в разработке", "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void RemoveWallet_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show("Функция удаления кошелька в разработке", "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void AddWallet_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show("Функция добавления кошелька в разработке", "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private async void Button_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var artistProfile = await _context.ArtistProfiles
                    .FirstOrDefaultAsync(a => a.UserId == Application.CurrentUser.UserId);

                if (artistProfile != null)
                {
                    var artistProfileWindow = new ArtistProfileWindow(Application.CurrentUser.UserId);
                    artistProfileWindow.Show();
                    return;
                }

                var activeApplication = await _context.ArtistApplications
                    .Include(a => a.Artist)
                    .FirstOrDefaultAsync(a => a.UserId == Application.CurrentUser.UserId &&
                                             (a.Status == "pending" || a.Status == "approved"));

                if (activeApplication != null)
                {
                    string message = activeApplication.Status == "pending"
                        ? "У вас есть заявка на рассмотрении. Ожидайте решения администратора."
                        : "Ваша заявка одобрена! Профиль художника будет создан в ближайшее время.";

                    MessageBox.Show(message, "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }

                var result = MessageBox.Show("У вас нет профиля художника. Хотите подать заявку?",
                    "Стать художником", MessageBoxButton.YesNo, MessageBoxImage.Question);

                if (result == MessageBoxResult.Yes)
                {
                    var becomeArtistWindow = new BecomeArtistWindow();
                    if (becomeArtistWindow.ShowDialog() == true)
                    {
                        MessageBox.Show("Заявка успешно подана! Ожидайте рассмотрения администратором.",
                            "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                        await LoadUserData();
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void Button_Click_1(object sender, RoutedEventArgs e)
        {
            var mainForm = new MainGallery();
            mainForm.Show();
            this.Close();
        }

        private async void ExpertProfileButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // Проверяем, есть ли у пользователя роль "Expert"
                var isArtExpert = await _context.Users
                    .Where(u => u.UserId == Application.CurrentUser.UserId)
                    .Select(u => u.Role.RoleId == 3)
                    .FirstOrDefaultAsync();

                if (isArtExpert)
                {
                    // Открываем окно профиля эксперта
                    var expertProfileWindow = new ExpertProfileWindow(Application.CurrentUser.UserId);
                    expertProfileWindow.Show();
                }
                else
                {
                    MessageBox.Show("Вы не искусствовед. Обратитесь к администратору для получения доступа.",
                        "Доступ запрещен", MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void CreateExpert_Click(object sender, RoutedEventArgs e)
        {
            var expertProfileWindow = new CreateExpertProfileWindow();
            expertProfileWindow.ShowDialog();
        }

        private void ViewApplications_Click(object sender, RoutedEventArgs e)
        {
            var artistApplication = new ArtistApplicationsWindow();
            artistApplication.Show();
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

            // Добавляем обработчик закрытия окна
            artworkWindow.Closed += (s, e) =>
            {
                // Вызываем обновление данных после закрытия окна
                RefreshDataAfterArtworkWindowClosed();
                CheckEmptyLists();
                if (FavoritesItemsControl.Items.Count == 0) // ← Проверка после удаления
                {
                    NoFavoritesText.Visibility = Visibility.Visible; // ← Показываем надпись
                }
            };

            artworkWindow.Show();
        }

        private async void RefreshDataAfterArtworkWindowClosed()
        {
            try
            {
                
                // Обновляем избранное и корзину
                await LoadFavoriteArtworks();
                await LoadCartItems();
                await UpdateFavoritesCount();
                
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Ошибка при обновлении данных: {ex.Message}");
            }
        }



        private void MyPurchasesButton_Click(object sender, RoutedEventArgs e)
        {
            var purchaseHistoryWindow = new PurchaseHistoryWindow();
            purchaseHistoryWindow.Owner = this;
            purchaseHistoryWindow.ShowDialog();
        }
    

    private async Task LoadUserTickets()
        {
            try
            {
                var tickets = await _context.TicketPurchases
                    .Include(tp => tp.Exhibition)
                    .Where(tp => tp.UserId == Application.CurrentUser.UserId)
                    .OrderByDescending(tp => tp.PurchasedAt)
                    .ToListAsync();

                var ticketViewModels = new List<TicketViewModel>();

                foreach (var ticket in tickets)
                {
                    // Создаем отдельный ViewModel для каждого билета (даже если их несколько)
                    for (int i = 0; i < ticket.Quantity; i++)
                    {
                        ticketViewModels.Add(new TicketViewModel
                        {
                            TicketPurchaseId = ticket.TicketPurchaseId,
                            ExhibitionName = ticket.Exhibition.Title,
                            Date = $"{ticket.Exhibition.StartDate:dd.MM.yyyy} - {ticket.Exhibition.EndDate:dd.MM.yyyy}",
                            Venue = ticket.Exhibition.Location ?? "Место не указано",
                            TicketType = ticket.TotalPrice == 0 ? "Бесплатный" : "Платный",
                            Price = ticket.TotalPrice / ticket.Quantity,
                            PurchaseDate = ticket.PurchasedAt, // ← Это должно быть правильное значение
                            TicketCode = $"{ticket.TicketCode}-{i + 1}",
                            Exhibition = ticket.Exhibition
                        });
                    }
                }

                TicketsList.ItemsSource = ticketViewModels;
                NoTicketsText.Visibility = ticketViewModels.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки билетов: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}

// Класс ViewModel для билета
public class TicketViewModel
{
    public int TicketPurchaseId { get; set; }
    public string ExhibitionName { get; set; }
    public string Date { get; set; }
    public string Venue { get; set; }
    public string TicketType { get; set; }
    public decimal Price { get; set; }
    public DateTime PurchaseDate { get; set; }
    public string TicketCode { get; set; }
    public Exhibition Exhibition { get; set; }

    public ICommand DownloadCommand => new RelayCommand(_ => DownloadTicket());

    private void DownloadTicket()
    {
        try
        {
            var user = ArtGallery.Data.Application.CurrentUser;

            if (user == null)
            {
                MessageBox.Show("User not authorized", "Error",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            Debug.WriteLine($"Downloading ticket for: {user.FirstName} {user.LastName}");

            var pdfService = new PdfTicketService();
            pdfService.GenerateTicketPdf(this);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error: {ex.Message}", "Error",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}

// RelayCommand для реализации команд
public class RelayCommand : ICommand
    {
        private readonly Action<object> _execute;
        private readonly Func<object, bool> _canExecute;

        public RelayCommand(Action<object> execute, Func<object, bool> canExecute = null)
        {
            _execute = execute;
            _canExecute = canExecute;
        }

        public bool CanExecute(object parameter) => _canExecute == null || _canExecute(parameter);
        public void Execute(object parameter) => _execute(parameter);

        public event EventHandler CanExecuteChanged
        {
            add { CommandManager.RequerySuggested += value; }
            remove { CommandManager.RequerySuggested -= value; }
        }
    }
