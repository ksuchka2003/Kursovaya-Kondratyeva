using ArtGallery.Data;
using ArtGallery.Data.Models;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;

namespace ArtGallery.Windows.Admin
{
    public partial class ArtistApplicationsWindow : Window
    {
        private readonly ApplicationDbContext _context;

        public ArtistApplicationsWindow()
        {
            InitializeComponent();
            _context = new ApplicationDbContext();
            Loaded += ArtistApplicationsWindow_Loaded;
            StatusFilterComboBox.SelectionChanged += DebugSelectionChanged;
            SortComboBox.SelectionChanged += DebugSelectionChanged;
        }

        private async void ArtistApplicationsWindow_Loaded(object sender, RoutedEventArgs e)
        {
            await LoadStatusFilter();
            await LoadApplications();
        }

        private async Task LoadStatusFilter()
        {
            try
            {
                Debug.WriteLine("LoadStatusFilter() called");

                var statuses = new List<string> { "Все", "Ожидающие", "Принятые", "Отклоненные" };
                StatusFilterComboBox.ItemsSource = statuses;

                // Устанавливаем SelectedItem после загрузки ItemsSource
                StatusFilterComboBox.SelectedItem = "Ожидающие";
                Debug.WriteLine("Status filter loaded");

                // Инициализируем комбобокс сортировки
                SortComboBox.Items.Clear();
                SortComboBox.Items.Add(new ComboBoxItem { Content = "Сначала старые" });
                SortComboBox.Items.Add(new ComboBoxItem { Content = "Сначала новые" });
                SortComboBox.SelectedIndex = 0;
                Debug.WriteLine("Sort combobox loaded");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"ERROR in LoadStatusFilter: {ex.Message}");
            }
        }

        private async Task LoadApplications()
        {
            try
            {
                Debug.WriteLine("LoadApplications() called");

                var applications = await _context.ArtistApplications
                    .Include(a => a.User)
                    .Include(a => a.Artist)
                    .AsNoTracking()
                    .ToListAsync();

                Debug.WriteLine($"Loaded {applications.Count} applications from database");

                // Сохраняем оригинальный список в Tag для фильтрации
                ApplicationsItemsControl.Tag = applications;
                Debug.WriteLine("Applications stored in Tag");

                // Устанавливаем исходный список
                ApplicationsItemsControl.ItemsSource = applications;
                Debug.WriteLine("ItemsSource set");

                // Применяем фильтры только если комбобоксы инициализированы
                if (StatusFilterComboBox != null && SortComboBox != null)
                {
                    Debug.WriteLine("Applying filters...");
                    ApplyFilters();
                }
                else
                {
                    Debug.WriteLine("ComboBoxes not ready, skipping filters");
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"ERROR in LoadApplications: {ex.Message}");
                MessageBox.Show($"Ошибка загрузки заявок: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ApplyFilters()
        {
            try
            {
                Debug.WriteLine("ApplyFilters() called");
                LogDebugInfo("ApplyFilters Start");

                // Проверяем, что данные загружены
                if (ApplicationsItemsControl == null)
                {
                    Debug.WriteLine("ERROR: ApplicationsItemsControl is null");
                    return;
                }

                if (ApplicationsItemsControl.Tag == null)
                {
                    Debug.WriteLine("ERROR: ApplicationsItemsControl.Tag is null");
                    return;
                }

                // Получаем оригинальный список из Tag
                if (ApplicationsItemsControl.Tag is not List<ArtistApplication> allApplications)
                {
                    Debug.WriteLine("ERROR: Tag is not List<ArtistApplication>");
                    return;
                }

                Debug.WriteLine($"Total applications: {allApplications.Count}");

                var filteredApplications = allApplications.AsEnumerable();

                // Фильтр по статусу
                if (StatusFilterComboBox != null && StatusFilterComboBox.SelectedItem != null)
                {
                    var selectedStatus = StatusFilterComboBox.SelectedItem.ToString();
                    Debug.WriteLine($"Selected status: {selectedStatus}");

                    filteredApplications = selectedStatus switch
                    {
                        "Ожидающие" => filteredApplications.Where(a => a.Status == "pending"),
                        "Принятые" => filteredApplications.Where(a => a.Status == "approved"),
                        "Отклоненные" => filteredApplications.Where(a => a.Status == "rejected"),
                        _ => filteredApplications
                    };

                    Debug.WriteLine($"After status filter: {filteredApplications.Count()} applications");
                }
                else
                {
                    Debug.WriteLine("Status filter not applied - combobox issues");
                }

                // Сортировка по дате
                if (SortComboBox != null && SortComboBox.SelectedItem != null)
                {
                    var sortComboBoxItem = SortComboBox.SelectedItem as ComboBoxItem;
                    var sortOption = sortComboBoxItem?.Content?.ToString();
                    Debug.WriteLine($"Sort option: {sortOption}");

                    filteredApplications = sortOption == "Сначала новые"
                        ? filteredApplications.OrderByDescending(a => a.ApplicationDate)
                        : filteredApplications.OrderBy(a => a.ApplicationDate);
                }
                else
                {
                    Debug.WriteLine("Using default sorting");
                    filteredApplications = filteredApplications.OrderBy(a => a.ApplicationDate);
                }

                // Обновляем ItemsSource
                var resultList = filteredApplications.ToList();
                Debug.WriteLine($"Final result count: {resultList.Count}");

                ApplicationsItemsControl.ItemsSource = resultList;

                LogDebugInfo("ApplyFilters End");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"EXCEPTION in ApplyFilters: {ex.Message}");
                Debug.WriteLine($"Stack Trace: {ex.StackTrace}");

                MessageBox.Show($"Ошибка применения фильтров: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void FilterApplications(object sender, SelectionChangedEventArgs e)
        {
            ApplyFilters();
        }

        private async void RefreshButton_Click(object sender, RoutedEventArgs e)
        {
            await LoadApplications();
        }

        private void ApplicationCard_MouseLeftButtonUp(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            if (sender is Border border && border.DataContext is ArtistApplication selectedApplication)
            {
                UpdateApplicationDetails(selectedApplication);
                DetailsPanel.Visibility = Visibility.Visible;
            }
        }

        private void UpdateApplicationDetails(ArtistApplication application)
        {
            // Информация о пользователе
            UserInfoText.Text = $"Логин: {application.User.Username}\n" +
                               $"Email: {application.User.Email}\n" +
                               $"Имя: {application.User.FirstName} {application.User.LastName}\n" +
                               $"Дата регистрации: {application.User.CreatedAt:dd.MM.yyyy}";

            // Информация о художнике
            ArtistInfoText.Text = $"ФИО: {application.Artist.FullName}\n" +
                                 $"Псевдоним: {application.Artist.Pseudonym ?? "нет"}\n" +
                                 $"Годы жизни: {application.Artist.BirthYear} - {application.Artist.DeathYear}\n" +
                                 $"Национальность: {application.Artist.Nationality ?? "не указана"}\n" +
                                 $"Направление: {application.Artist.PaintingStyle}\n" +
                                 $"Образование: {application.Artist.Education ?? "не указано"}\n" +
                                 $"Техники: {application.Artist.Techniques}\n\n" +
                                 $"Биография: {application.Artist.Bio}";
        }

        private async void ApproveButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.Tag is int applicationId)
            {
                await ProcessApplication(applicationId, true);
            }
        }

        private async void RejectButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.Tag is int applicationId)
            {
                await ProcessApplication(applicationId, false);
            }
        }

        private async Task ProcessApplication(int applicationId, bool approve)
        {
            try
            {
                using var transaction = await _context.Database.BeginTransactionAsync();

                var application = await _context.ArtistApplications
                    .Include(a => a.Artist)
                    .Include(a => a.User)
                    .FirstOrDefaultAsync(a => a.ApplicationId == applicationId);

                if (application == null)
                {
                    MessageBox.Show("Заявка не найдена", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                if (application.Status != "pending")
                {
                    MessageBox.Show("Заявка уже обработана", "Информация",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }

                if (approve)
                {
                    // Принимаем заявку
                    application.Status = "approved";
                    application.Artist.UserId = application.UserId;
                    application.Artist.Status = "active";
                    application.Artist.ApprovedAt = DateTime.SpecifyKind(DateTime.UtcNow, DateTimeKind.Utc);

                    // Меняем роль пользователя на художника (предположим, что RoleId = 2)
                    application.User.RoleId = 2;

                    MessageBox.Show("Заявка принята. Пользователь теперь художник.", "Успех",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                }
                else
                {
                    // Отклоняем заявку
                    application.Status = "rejected";
                    application.Artist.Status = "rejected";

                    MessageBox.Show("Заявка отклонена.", "Успех",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                }

                application.UpdatedAt = DateTime.SpecifyKind(DateTime.UtcNow, DateTimeKind.Utc);

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                // Обновляем данные
                await LoadApplications();

                // Скрываем панель деталей после обработки
                DetailsPanel.Visibility = Visibility.Collapsed;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка обработки заявки: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // Конвертер для активации кнопок только для pending статуса
        public class StatusToBoolConverter : IValueConverter
        {
            public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
            {
                return value?.ToString() == "pending";
            }

            public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
            {
                throw new NotImplementedException();
            }
        }

        private void LogDebugInfo(string methodName)
        {
            Debug.WriteLine($"=== {methodName} DEBUG INFO ===");
            Debug.WriteLine($"ApplicationsItemsControl: {ApplicationsItemsControl != null}");
            Debug.WriteLine($"ApplicationsItemsControl.Tag: {ApplicationsItemsControl?.Tag != null}");
            Debug.WriteLine($"StatusFilterComboBox: {StatusFilterComboBox != null}");
            Debug.WriteLine($"StatusFilterComboBox.SelectedItem: {StatusFilterComboBox?.SelectedItem != null}");
            Debug.WriteLine($"SortComboBox: {SortComboBox != null}");
            Debug.WriteLine($"SortComboBox.SelectedItem: {SortComboBox?.SelectedItem != null}");

            if (ApplicationsItemsControl?.Tag != null)
            {
                var apps = ApplicationsItemsControl.Tag as List<ArtistApplication>;
                Debug.WriteLine($"Applications count: {apps?.Count ?? 0}");
            }
            Debug.WriteLine("=============================");
        }

        private void DebugSelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            var comboBox = sender as ComboBox;
            Debug.WriteLine($"SelectionChanged in {comboBox?.Name}");
            Debug.WriteLine($"SelectedItem: {comboBox?.SelectedItem}");
            Debug.WriteLine($"SelectedIndex: {comboBox?.SelectedIndex}");
        }
    }
}