using System;
using System.Linq;
using System.Windows;
using Microsoft.EntityFrameworkCore;
using ArtGallery.Data;
using ArtGallery.Data.Models;

namespace ArtGallery.Windows.UserWindows
{
    public partial class PurchaseDetailWindow : Window
    {
        private readonly Purchase _purchase;

        public PurchaseDetailWindow(Purchase purchase)
        {
            InitializeComponent();
            _purchase = purchase;
            Loaded += PurchaseDetailWindow_Loaded;
        }

        private async void PurchaseDetailWindow_Loaded(object sender, RoutedEventArgs e)
        {
            try
            {
                await LoadPurchaseDetails();
                DisplayPurchaseDetails();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки данных: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                Close();
            }
        }

        private async Task LoadPurchaseDetails()
        {
            using var context = new ApplicationDbContext();

            // Загружаем полную информацию о покупке
            var fullPurchase = await context.Purchases
                .Include(p => p.Artwork)
                .Include(p => p.Artist)
                .Include(p => p.User)
                .FirstOrDefaultAsync(p => p.PurchaseId == _purchase.PurchaseId);

            if (fullPurchase != null)
            {
                _purchase.Artwork = fullPurchase.Artwork;
                _purchase.Artist = fullPurchase.Artist;
                _purchase.User = fullPurchase.User;
            }
        }

        private void DisplayPurchaseDetails()
        {
            // Информация о картине
            ArtworkTitleText.Text = $"Название: {_purchase.Artwork?.Title ?? "Неизвестно"}";
            ArtistNameText.Text = $"Художник: {_purchase.Artist?.FullName ?? "Неизвестен"}";
            ArtworkYearText.Text = $"Год создания: {_purchase.Artwork?.CreationYear?.ToString() ?? "Неизвестен"}";

            // Финансовая информация
            SalePriceText.Text = $"{_purchase.SalePrice:N0}₽";
            CommissionText.Text = $"{_purchase.CommissionAmount:N0}₽ ({_purchase.CommissionPercentage * 100}%)";
            FinalAmountText.Text = $"{_purchase.FinalAmount:N0}₽";

            // Информация о платеже
            PaymentMethodText.Text = $"Способ оплаты: {_purchase.PaymentMethod ?? "Не указан"}";
            PaymentStatusText.Text = $"Статус: {_purchase.PaymentStatus ?? "Неизвестен"}";
            PurchaseDateText.Text = $"Дата покупки: {_purchase.PurchasedAt:dd.MM.yyyy HH:mm}";
            CompletionDateText.Text = _purchase.CompletedAt.HasValue
                ? $"Дата завершения: {_purchase.CompletedAt.Value:dd.MM.yyyy HH:mm}"
                : "Статус: В обработке";

            // Информация о художнике
            if (_purchase.Artist != null)
            {
                ArtistInfoText.Text = $"Художник: {_purchase.Artist.FullName}\n" +
                                     $"Специализация: {_purchase.Artist.PaintingStyle ?? "Не указана"}";
            }
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}