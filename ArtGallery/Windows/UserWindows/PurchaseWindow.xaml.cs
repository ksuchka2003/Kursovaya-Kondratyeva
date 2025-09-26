using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using Microsoft.EntityFrameworkCore;
using ArtGallery.Data;
using ArtGallery.Data.Models;
using Application = ArtGallery.Data.Application;
using System.IO;
using System.Windows.Media.Imaging;

namespace ArtGallery.Windows.UserWindows
{
    public partial class PurchaseWindow : Window
    {
        private readonly ApplicationDbContext _context;
        private readonly List<int> _artworkIds;
        private List<Artwork> _artworks;
        private decimal _commissionPercentage = 0.15m; // 15% комиссия

        public bool PurchaseCompleted { get; private set; }

        public PurchaseWindow(List<int> artworkIds)
        {
            InitializeComponent();
            _context = new ApplicationDbContext();
            _artworkIds = artworkIds ?? new List<int>();
            Loaded += PurchaseWindow_Loaded;
        }

        private async void PurchaseWindow_Loaded(object sender, RoutedEventArgs e)
        {
            try
            {
                await LoadArtworksData();
                InitializePaymentMethods();
                CalculateTotals();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки данных: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                Close();
            }
        }

        private async Task LoadArtworksData()
        {
            _artworks = await _context.Artworks
                .Include(a => a.Artist)
                .Where(a => _artworkIds.Contains(a.ArtworkId))
                .ToListAsync();

            if (_artworks == null || !_artworks.Any())
            {
                MessageBox.Show("Картины не найдены", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                Close();
                return;
            }

            // Проверяем доступность картин
            foreach (var artwork in _artworks.ToList())
            {
                if (artwork.IsSold == true)
                {
                    MessageBox.Show($"Картина '{artwork.Title}' уже продана и будет удалена из заказа",
                        "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
                    _artworks.Remove(artwork);
                }
                else if (artwork.IsForSale != true || !artwork.Price.HasValue)
                {
                    MessageBox.Show($"Картина '{artwork.Title}' не доступна для покупки и будет удалена из заказа",
                        "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
                    _artworks.Remove(artwork);
                }
            }

            if (!_artworks.Any())
            {
                MessageBox.Show("Нет доступных картин для покупки", "Информация",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                Close();
                return;
            }

            // Заполняем список картин
            SelectedArtworksListBox.ItemsSource = _artworks;
            SelectedArtworksListBox.SelectedIndex = 0;

            // Показываем информацию о первой картине
            ShowArtworkDetails(_artworks.First());
        }

        private void ShowArtworkDetails(Artwork artwork)
        {
            ArtworkTitleText.Text = artwork.Title;
            ArtistNameText.Text = artwork.Artist?.FullName ?? "Неизвестный художник";
            YearText.Text = artwork.CreationYear?.ToString() ?? "Неизвестен";

            // Загружаем изображение с использованием улучшенного метода
            SetImageSource(ArtworkImage, artwork.ImageUrl);
        }

        private void SelectedArtworksListBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (SelectedArtworksListBox.SelectedItem is Artwork selectedArtwork)
            {
                ShowArtworkDetails(selectedArtwork);
            }
        }

        // Новый метод для установки изображения (взят из ArtworkDetailWindow)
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

        // Новый метод для получения пути к изображению (взят из ArtworkDetailWindow)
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

        // Новый метод для установки изображения по умолчанию (взят из ArtworkDetailWindow)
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

        private void InitializePaymentMethods()
        {
            PaymentMethodComboBox.Items.Add("Банковская карта");
            PaymentMethodComboBox.Items.Add("ЮMoney");
            PaymentMethodComboBox.Items.Add("QIWI");
            PaymentMethodComboBox.Items.Add("СБП");
            PaymentMethodComboBox.SelectedIndex = 0;
        }

        private void CalculateTotals()
        {
            if (_artworks == null || !_artworks.Any()) return;

            decimal totalPrice = _artworks.Sum(a => a.Price ?? 0);
            decimal commissionAmount = totalPrice * _commissionPercentage;
            decimal finalAmount = totalPrice + commissionAmount; // Комиссия добавляется поверх стоимости

            ArtworksCountText.Text = _artworks.Count.ToString();
            TotalPriceText.Text = $"{totalPrice:N0}₽";
            CommissionAmountText.Text = $"{commissionAmount:N0}₽";
            FinalAmountText.Text = $"{finalAmount:N0}₽";
        }

        private void PaymentMethodComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            UpdatePaymentFields();
        }

        private void UpdatePaymentFields()
        {
            string method = PaymentMethodComboBox.SelectedItem?.ToString();

            CardFields.Visibility = method == "Банковская карта" ? Visibility.Visible : Visibility.Collapsed;
            WalletFields.Visibility = method == "ЮMoney" || method == "QIWI" ? Visibility.Visible : Visibility.Collapsed;
            SBPFields.Visibility = method == "СБП" ? Visibility.Visible : Visibility.Collapsed;
        }

        private bool ValidatePaymentData()
        {
            string method = PaymentMethodComboBox.SelectedItem?.ToString();

            if (string.IsNullOrEmpty(method))
            {
                MessageBox.Show("Выберите способ оплаты", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }

            if (method == "Банковская карта")
            {
                if (string.IsNullOrEmpty(CardNumberTextBox.Text) || CardNumberTextBox.Text.Length != 16)
                {
                    MessageBox.Show("Введите корректный номер карты (16 цифр)", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    return false;
                }

                if (string.IsNullOrEmpty(ExpiryTextBox.Text) || !ExpiryTextBox.Text.Contains('/'))
                {
                    MessageBox.Show("Введите срок действия в формате ММ/ГГ", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    return false;
                }

                if (string.IsNullOrEmpty(CVCTextBox.Text) || CVCTextBox.Text.Length != 3)
                {
                    MessageBox.Show("Введите корректный CVC код (3 цифры)", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    return false;
                }
            }
            else if (method == "ЮMoney" || method == "QIWI")
            {
                if (string.IsNullOrEmpty(WalletNumberTextBox.Text))
                {
                    MessageBox.Show("Введите номер кошелька", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    return false;
                }
            }

            if (!AgreeCheckBox.IsChecked == true)
            {
                MessageBox.Show("Подтвердите согласие с условиями покупки", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }

            return true;
        }

        private async void PurchaseButton_Click(object sender, RoutedEventArgs e)
        {
            if (!ValidatePaymentData()) return;

            try
            {
                PurchaseButton.IsEnabled = false;

                decimal totalPrice = _artworks.Sum(a => a.Price ?? 0);
                decimal commissionAmount = totalPrice * _commissionPercentage;
                decimal finalAmount = totalPrice + commissionAmount;

                // Создаем записи о покупках для каждой картины
                foreach (var artwork in _artworks)
                {
                    var purchase = new Purchase
                    {
                        ArtworkId = artwork.ArtworkId,
                        UserId = Application.CurrentUser.UserId,
                        ArtistId = artwork.ArtistId,
                        SalePrice = artwork.Price.Value,
                        CommissionPercentage = _commissionPercentage,
                        CommissionAmount = artwork.Price.Value * _commissionPercentage,
                        FinalAmount = artwork.Price.Value * (1 + _commissionPercentage), // Комиссия добавляется
                        PaymentMethod = PaymentMethodComboBox.SelectedItem?.ToString(),
                        PaymentStatus = "completed",
                        PurchasedAt = DateTime.UtcNow,
                        CompletedAt = DateTime.UtcNow
                    };

                    // Помечаем картину как проданную
                    artwork.IsSold = true;
                    artwork.IsForSale = false;

                    _context.Purchases.Add(purchase);
                }

                // Увеличиваем счетчик заказов пользователя
                var user = await _context.Users.FindAsync(Application.CurrentUser.UserId);
                if (user != null)
                {
                    user.OrdersCount += _artworks.Count;
                }

                // Сохраняем изменения
                await _context.SaveChangesAsync();

                PurchaseCompleted = true;

                MessageBox.Show($"Покупка {_artworks.Count} картин успешно завершена!", "Успех",
                    MessageBoxButton.OK, MessageBoxImage.Information);

                DialogResult = true;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при оформлении покупки: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                PurchaseButton.IsEnabled = true;
            }
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }

        private void TermsHyperlink_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show("Условия покупки:\n\n1. После покупки право собственности на произведение искусства переходит к покупателю.\n2. Возврат возможен в течение 14 дней при сохранении оригинального состояния.\n3. Комиссия платформы составляет 15% от стоимости произведения.",
                "Условия покупки", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        protected override void OnClosed(EventArgs e)
        {
            _context?.Dispose();
            base.OnClosed(e);
        }
    }
}