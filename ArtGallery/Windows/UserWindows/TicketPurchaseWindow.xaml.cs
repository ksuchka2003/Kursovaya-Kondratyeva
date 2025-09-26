using ArtGallery.Data;
using ArtGallery.Data.Models;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using Application = ArtGallery.Data.Application;

namespace ArtGallery.Windows.UserWindows
{
    public partial class TicketPurchaseWindow : Window
    {
        private readonly ApplicationDbContext _context;
        private readonly int _exhibitionId;
        private Exhibition _exhibition;
        private int _quantity = 1;
        private decimal _ticketPrice;

        public bool PurchaseCompleted { get; private set; }

        public TicketPurchaseWindow(int exhibitionId)
        {
            InitializeComponent();
            _context = new ApplicationDbContext();
            _exhibitionId = exhibitionId;

            // Инициализируем видимость полей
            InitializePaymentVisibility();

            Loaded += TicketPurchaseWindow_Loaded;
        }


        private void InitializePaymentVisibility()
        {
            // Изначально скрываем все поля оплаты
            CardFields.Visibility = Visibility.Collapsed;
            WalletFields.Visibility = Visibility.Collapsed;
            SBPFields.Visibility = Visibility.Collapsed;
        }

        private async void TicketPurchaseWindow_Loaded(object sender, RoutedEventArgs e)
        {
            try
            {
                await LoadExhibitionData();
                InitializePaymentMethods();
               // UpdatePrice();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки данных: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                Close();
            }
        }

        private async Task LoadExhibitionData()
        {
            _exhibition = await _context.Exhibitions
                .FirstOrDefaultAsync(e => e.ExhibitionId == _exhibitionId);

            if (_exhibition == null)
            {
                MessageBox.Show("Выставка не найдена", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                Close();
                return;
            }

            _ticketPrice = _exhibition.TicketPrice ?? 0;

            // Заполняем информацию о выставке
            ExhibitionTitleText.Text = _exhibition.Title;
            ExhibitionDatesText.Text = $"{_exhibition.StartDate:dd.MM.yyyy} - {_exhibition.EndDate:dd.MM.yyyy}";
            ExhibitionLocationText.Text = _exhibition.Location ?? "Место не указано";
            TicketPriceText.Text = _ticketPrice > 0 ? $"{_ticketPrice:N0}₽" : "Бесплатно";

            // Вызываем UpdatePrice после установки всех значений
            UpdatePrice();

            // Обновляем видимость полей оплаты
            UpdatePaymentFields();
        }

        private void InitializePaymentMethods()
        {
            PaymentMethodComboBox.Items.Add("Банковская карта");
            PaymentMethodComboBox.Items.Add("ЮMoney");
            PaymentMethodComboBox.Items.Add("QIWI");
            PaymentMethodComboBox.Items.Add("СБП");
            PaymentMethodComboBox.SelectedIndex = 0;

            // Инициализируем видимость полей после выбора способа оплаты
            UpdatePaymentFields();
        }

        private void UpdatePrice()
        {
            if (TotalPriceText == null) return;

            decimal total = _ticketPrice * _quantity;
            TotalPriceText.Text = total > 0 ? $"{total:N0}₽" : "Бесплатно";

            if (_ticketPrice == 0)
            {
                PaymentMethodComboBox.Visibility = Visibility.Collapsed;
                CardFields.Visibility = Visibility.Collapsed;
                WalletFields.Visibility = Visibility.Collapsed;
                SBPFields.Visibility = Visibility.Collapsed;

                if (PurchaseButton != null)
                    PurchaseButton.Content = "ПОЛУЧИТЬ БИЛЕТ";
            }
            else
            {
                PaymentMethodComboBox.Visibility = Visibility.Visible;
                // Обновляем видимость полей в зависимости от выбранного способа оплаты
                UpdatePaymentFields();
            }
        }

        private void QuantityTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (int.TryParse(QuantityTextBox.Text, out int quantity) && quantity > 0 && quantity <= 10)
            {
                _quantity = quantity;
                UpdatePrice();
            }
            else
            {
                QuantityTextBox.Text = _quantity.ToString();
            }
        }

        private void IncreaseQuantity_Click(object sender, RoutedEventArgs e)
        {
            if (_quantity < 10)
            {
                _quantity++;
                QuantityTextBox.Text = _quantity.ToString();
            }
        }

        private void DecreaseQuantity_Click(object sender, RoutedEventArgs e)
        {
            if (_quantity > 1)
            {
                _quantity--;
                QuantityTextBox.Text = _quantity.ToString();
            }
        }

        private void PaymentMethodComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            UpdatePaymentFields();
        }

        private void UpdatePaymentFields()
        {
            if (_ticketPrice == 0) return;
            if (PaymentMethodComboBox == null) return;

            string method = PaymentMethodComboBox.SelectedItem?.ToString();

            // Сначала скрываем все поля
            if (CardFields != null) CardFields.Visibility = Visibility.Collapsed;
            if (WalletFields != null) WalletFields.Visibility = Visibility.Collapsed;
            if (SBPFields != null) SBPFields.Visibility = Visibility.Collapsed;

            // Показываем только нужные поля
            if (method == "Банковская карта" && CardFields != null)
            {
                CardFields.Visibility = Visibility.Visible;
            }
            else if ((method == "ЮMoney" || method == "QIWI") && WalletFields != null)
            {
                WalletFields.Visibility = Visibility.Visible;
            }
            else if (method == "СБП" && SBPFields != null)
            {
                SBPFields.Visibility = Visibility.Visible;
            }
        }

        private bool ValidatePaymentData()
        {
            if (_ticketPrice > 0)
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
                    if (string.IsNullOrEmpty(CardNumberTextBox.Text) || !Regex.IsMatch(CardNumberTextBox.Text, @"^\d{16}$"))
                    {
                        MessageBox.Show("Введите корректный номер карты (16 цифр)", "Ошибка",
                            MessageBoxButton.OK, MessageBoxImage.Warning);
                        return false;
                    }

                    if (string.IsNullOrEmpty(ExpiryTextBox.Text) || !Regex.IsMatch(ExpiryTextBox.Text, @"^\d{2}/\d{2}$"))
                    {
                        MessageBox.Show("Введите срок действия в формате ММ/ГГ", "Ошибка",
                            MessageBoxButton.OK, MessageBoxImage.Warning);
                        return false;
                    }

                    if (string.IsNullOrEmpty(CVCTextBox.Text) || !Regex.IsMatch(CVCTextBox.Text, @"^\d{3}$"))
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

                decimal totalPrice = _ticketPrice * _quantity;

                // Генерируем уникальный код билета
                string ticketCode = GenerateTicketCode();

                var ticketPurchase = new TicketPurchase
                {
                    UserId = Application.CurrentUser.UserId,
                    ExhibitionId = _exhibitionId,
                    Quantity = _quantity,
                    TotalPrice = totalPrice,
                    PaymentMethod = _ticketPrice > 0 ? PaymentMethodComboBox.SelectedItem?.ToString() : "Бесплатно",
                    PaymentStatus = _ticketPrice > 0 ? "completed" : "free",
                    PurchasedAt = DateTime.UtcNow,
                    TicketCode = ticketCode
                };

                _context.TicketPurchases.Add(ticketPurchase);

                // Обновляем счетчик билетов пользователя
                var user = await _context.Users.FindAsync(Application.CurrentUser.UserId);
                if (user != null)
                {
                    user.TicketsCount += _quantity;
                }

                await _context.SaveChangesAsync();

                PurchaseCompleted = true;

                MessageBox.Show($"Билет(ы) успешно приобретены!\nКод билета: {ticketCode}", "Успех",
                    MessageBoxButton.OK, MessageBoxImage.Information);

                DialogResult = true;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при покупке билетов: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                PurchaseButton.IsEnabled = true;
            }
        }

        private string GenerateTicketCode()
        {
            return $"TKT-{DateTime.Now:yyyyMMdd}-{Guid.NewGuid().ToString().Substring(0, 8).ToUpper()}";
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }

        private void TermsHyperlink_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show("Условия покупки билетов:\n\n1. Билеты не подлежат возврату и обмену.\n2. Присутствие на выставке подтверждается предъявлением кода билета.\n3. Организатор оставляет за собой право изменить программу выставки.",
                "Условия покупки", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        protected override void OnClosed(EventArgs e)
        {
            _context?.Dispose();
            base.OnClosed(e);
        }
    }
}