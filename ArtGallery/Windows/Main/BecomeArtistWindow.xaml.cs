using ArtGallery.Data;
using ArtGallery.Data.Models;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using Application = ArtGallery.Data.Application;

namespace ArtGallery.Windows.Artist
{
    public partial class BecomeArtistWindow : Window
    {
        private readonly ApplicationDbContext _context;
        private string CurrentUserFullName => $"{Application.CurrentUser?.FirstName} {Application.CurrentUser?.LastName}".Trim();

        public BecomeArtistWindow()
        {
            InitializeComponent();
            _context = new ApplicationDbContext();

            DataContext = this;
        }

        private void NumberValidationTextBox(object sender, TextCompositionEventArgs e)
        {
            e.Handled = !char.IsDigit(e.Text, 0);
        }

        private async void SubmitApplicationButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (!ValidateInput())
                    return;

                if (Application.CurrentUser == null)
                {
                    MessageBox.Show("Пользователь не авторизован", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                // Проверяем, не подал ли пользователь уже заявку
                var existingApplication = await _context.ArtistApplications
                    .Include(a => a.Artist)
                    .FirstOrDefaultAsync(a => a.UserId == Application.CurrentUser.UserId);

                if (existingApplication != null)
                {
                    MessageBox.Show($"У вас уже есть активная заявка со статусом: {existingApplication.Status}",
                        "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }

                using var transaction = await _context.Database.BeginTransactionAsync();

                try
                {
                    // Создаем профиль художника с пустым UserId
                    var artistProfile = new ArtistProfile
                    {
                        FullName = FullNameTextBox.Text.Trim(),
                        Pseudonym = string.IsNullOrWhiteSpace(PseudonymTextBox.Text) ? null : PseudonymTextBox.Text.Trim(),
                        BirthYear = int.TryParse(BirthYearTextBox.Text, out int birthYear) ? birthYear : null,
                        DeathYear = int.TryParse(DeathYearTextBox.Text, out int deathYear) ? deathYear : null,
                        Nationality = string.IsNullOrWhiteSpace(NationalityTextBox.Text) ? null : NationalityTextBox.Text.Trim(),
                        PaintingStyle = PaintingStyleTextBox.Text.Trim(),
                        Education = string.IsNullOrWhiteSpace(EducationTextBox.Text) ? null : EducationTextBox.Text.Trim(),
                        Techniques = TechniquesTextBox.Text.Trim(),
                        Bio = BioTextBox.Text.Trim(),
                        Status = "pending",
                        CreatedAt = DateTime.SpecifyKind(DateTime.UtcNow, DateTimeKind.Utc), // Явно указываем UTC
                        ApprovedAt = null,
                        UserId = null
                    };

                    _context.ArtistProfiles.Add(artistProfile);
                    await _context.SaveChangesAsync();

                    // Создаем заявку
                    var application = new ArtistApplication
                    {
                        UserId = Application.CurrentUser.UserId,
                        ArtistId = artistProfile.ArtistId,
                        Status = "pending",
                        ApplicationDate = DateTime.SpecifyKind(DateTime.UtcNow, DateTimeKind.Utc), // Явно указываем UTC
                        CreatedAt = DateTime.SpecifyKind(DateTime.UtcNow, DateTimeKind.Utc), // Явно указываем UTC
                        UpdatedAt = DateTime.SpecifyKind(DateTime.UtcNow, DateTimeKind.Utc) // Явно указываем UTC
                    };

                    _context.ArtistApplications.Add(application);
                    await _context.SaveChangesAsync();

                    await transaction.CommitAsync();

                   

                    DialogResult = true;
                    Close();
                }
                catch (Exception ex)
                {
                    await transaction.RollbackAsync();
                    string errorDetails = ex.Message;
                    if (ex.InnerException != null)
                    {
                        errorDetails += $"\n\nДетали: {ex.InnerException.Message}";
                    }
                    throw new Exception($"Ошибка при создании заявки: {errorDetails}", ex);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка подачи заявки: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private bool ValidateInput()
        {
            if (string.IsNullOrWhiteSpace(FullNameTextBox.Text))
            {
                ShowStatus("Введите полное имя");
                return false;
            }

            if (!int.TryParse(BirthYearTextBox.Text, out int birthYear) || birthYear < 1000 || birthYear > DateTime.Now.Year)
            {
                ShowStatus("Введите корректный год рождения");
                return false;
            }

            if (!string.IsNullOrEmpty(DeathYearTextBox.Text))
            {
                if (!int.TryParse(DeathYearTextBox.Text, out int deathYear) || deathYear < birthYear || deathYear > DateTime.Now.Year)
                {
                    ShowStatus("Введите корректный год смерти");
                    return false;
                }
            }

            if (string.IsNullOrWhiteSpace(PaintingStyleTextBox.Text))
            {
                ShowStatus("Введите направление живописи");
                return false;
            }

            if (string.IsNullOrWhiteSpace(TechniquesTextBox.Text))
            {
                ShowStatus("Введите используемые техники");
                return false;
            }

            if (string.IsNullOrWhiteSpace(BioTextBox.Text))
            {
                ShowStatus("Введите биографию/описание");
                return false;
            }

            HideStatus();
            return true;
        }

        private void ShowStatus(string message)
        {
            StatusText.Text = message;
            StatusText.Visibility = Visibility.Visible;
        }

        private void HideStatus()
        {
            StatusText.Visibility = Visibility.Collapsed;
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            // Автозаполнение полей из данных пользователя
            if (Application.CurrentUser != null)
            {
                FullNameTextBox.Text = CurrentUserFullName;
            }
        }
    }
}