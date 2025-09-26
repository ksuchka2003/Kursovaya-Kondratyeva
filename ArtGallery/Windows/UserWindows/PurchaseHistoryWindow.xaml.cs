using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Microsoft.EntityFrameworkCore;
using ArtGallery.Data;
using ArtGallery.Data.Models;
using Application = ArtGallery.Data.Application;

namespace ArtGallery.Windows.UserWindows
{
    public partial class PurchaseHistoryWindow : Window
    {
        private readonly ApplicationDbContext _context;
        private List<Purchase> _purchases;

        public PurchaseHistoryWindow()
        {
            InitializeComponent();
            _context = new ApplicationDbContext();
            Loaded += PurchaseHistoryWindow_Loaded;
        }

        private async void PurchaseHistoryWindow_Loaded(object sender, RoutedEventArgs e)
        {
            try
            {
                await LoadPurchases();
                DisplayPurchases();
                UpdateStatistics();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки данных: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                Close();
            }
        }

        private async Task LoadPurchases()
        {
            if (Application.CurrentUser == null)
            {
                MessageBox.Show("Пользователь не авторизован", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                Close();
                return;
            }

            _purchases = await _context.Purchases
                .Include(p => p.Artwork)
                .Include(p => p.Artist)
                .Where(p => p.UserId == Application.CurrentUser.UserId)
                .OrderByDescending(p => p.PurchasedAt)
                .ToListAsync();
        }

        private void DisplayPurchases()
        {
            PurchasesContainer.Children.Clear();

            if (_purchases == null || !_purchases.Any())
            {
                var noPurchasesText = new TextBlock
                {
                    Text = "У вас пока нет покупок",
                    Style = (System.Windows.Style)FindResource("TextStyle"),
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Margin = new Thickness(0, 50, 0, 0)
                };
                PurchasesContainer.Children.Add(noPurchasesText);
                return;
            }

            // Группируем покупки по дате
            var groupedPurchases = _purchases
                .GroupBy(p => p.PurchasedAt.Date)
                .OrderByDescending(g => g.Key);

            foreach (var group in groupedPurchases)
            {
                // Заголовок с датой
                var dateHeader = new TextBlock
                {
                    Text = group.Key.ToString("dd.MM.yyyy"),
                    Style = (System.Windows.Style)FindResource("TextStyle"),
                    //FontWeight = FontWeight.Bold,
                    FontSize = 16,
                    Margin = new Thickness(0, 0, 0, 10)
                };
                PurchasesContainer.Children.Add(dateHeader);

                // Покупки за эту дату
                foreach (var purchase in group.OrderByDescending(p => p.PurchasedAt))
                {
                    AddPurchaseItem(purchase);
                }
            }
        }

        private void AddPurchaseItem(Purchase purchase)
        {
            var border = new Border
            {
                Style = (System.Windows.Style)FindResource("PurchaseItemBorder")
            };

            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            // Информация о покупке
            var stackPanel = new StackPanel();

            var titleText = new TextBlock
            {
                Text = purchase.Artwork?.Title ?? "Неизвестная картина",
                Style = (System.Windows.Style)FindResource("TextStyle"),
                
            };

            var artistText = new TextBlock
            {
                Text = purchase.Artist?.FullName ?? "Неизвестный художник",
                Style = (System.Windows.Style)FindResource("TextStyle"),
                
            };

            var priceText = new TextBlock
            {
                Text = $"Сумма: {purchase.FinalAmount:N0}₽",
                Style = (System.Windows.Style)FindResource("TextStyle")
            };

            var dateText = new TextBlock
            {
                Text = $"Время: {purchase.PurchasedAt:HH:mm}",
                Style = (System.Windows.Style)FindResource("TextStyle"),
                FontSize = 12
            };

            stackPanel.Children.Add(titleText);
            stackPanel.Children.Add(artistText);
            stackPanel.Children.Add(priceText);
            stackPanel.Children.Add(dateText);

            Grid.SetColumn(stackPanel, 0);
            grid.Children.Add(stackPanel);

            // Кнопка деталей
            var detailsButton = new Button
            {
                Content = "Детали",
                Style = (System.Windows.Style)FindResource("ActionButton"),
                Tag = purchase.PurchaseId
            };
            detailsButton.Click += DetailsButton_Click;

            Grid.SetColumn(detailsButton, 1);
            grid.Children.Add(detailsButton);

            border.Child = grid;
            PurchasesContainer.Children.Add(border);
        }

        private void DetailsButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.Tag is int purchaseId)
            {
                var purchase = _purchases.FirstOrDefault(p => p.PurchaseId == purchaseId);
                if (purchase != null)
                {
                    var detailWindow = new PurchaseDetailWindow(purchase);
                    detailWindow.Owner = this;
                    detailWindow.ShowDialog();
                }
            }
        }

        private void UpdateStatistics()
        {
            if (_purchases == null || !_purchases.Any())
            {
                TotalPurchasesText.Text = "0";
                TotalArtworksText.Text = "0";
                TotalAmountText.Text = "0₽";
                return;
            }

            TotalPurchasesText.Text = _purchases.Count.ToString();
            TotalArtworksText.Text = _purchases.Count.ToString(); // Одна покупка = одна картина
            TotalAmountText.Text = $"{_purchases.Sum(p => p.FinalAmount):N0}₽";
        }

        protected override void OnClosed(EventArgs e)
        {
            _context?.Dispose();
            base.OnClosed(e);
        }
    }
}