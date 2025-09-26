using ArtGallery.Data;
using ArtGallery.Data.Models;
using ArtGallery.Windows.User;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media.Imaging;
using Application = ArtGallery.Data.Application;
using Path = System.IO.Path;

namespace ArtGallery.Windows.Main
{
    public partial class ExhibitionsWindow : Window
    {
        private readonly ApplicationDbContext _context;
        private List<Exhibition> _allExhibitions;
        private ExhibitionFilter _currentFilter = new ExhibitionFilter();
        private bool _isFiltersInitialized = false;

        public class ExhibitionFilter
        {
            public string TitlePattern { get; set; }
            public string ExpertNamePattern { get; set; }
            public string LocationPattern { get; set; }
            public string ArtworkNamePattern { get; set; }
            public DateTime? StartDateFrom { get; set; }
            public DateTime? StartDateTo { get; set; }
            public DateTime? EndDateFrom { get; set; }
            public DateTime? EndDateTo { get; set; }
            public decimal? MinPrice { get; set; }
            public decimal? MaxPrice { get; set; }
            public string PriceSortOrder { get; set; }
            public bool? OnlyVirtual { get; set; }
            public bool? OnlyPhysical { get; set; }
        }

        public ExhibitionsWindow()
        {
            InitializeComponent();
            _context = new ApplicationDbContext();
            Loaded += ExhibitionsWindow_Loaded;
        }

        private async void ExhibitionsWindow_Loaded(object sender, RoutedEventArgs e)
        {
            if (Application.CurrentUser != null)
            {
                profileImage.Source = Application.CurrentUserAvatar;
                usernameTextBlock.Text = Application.CurrentUser.Username;
            }
            else
            {
                Application.SetDefaultAvatar();
                profileImage.Source = Application.CurrentUserAvatar;
            }

            try
            {
                await LoadExhibitions();
                _isFiltersInitialized = true;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки выставок: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async Task LoadExhibitions()
        {
            _allExhibitions = await _context.Exhibitions
                .Include(e => e.Expert)
                .Include(e => e.ExhibitionArtworks)
                    .ThenInclude(ea => ea.Artwork)
                .Where(e => e.IsPublished == true && e.CoverImageUrl != null && e.CoverImageUrl != "")
                .OrderByDescending(e => e.StartDate)
                .ToListAsync();

            ApplyFilters();
        }

        private void ApplyFilters()
        {
            if (_allExhibitions == null) return;

            var filtered = _allExhibitions.AsEnumerable();

            // Фильтр по названию выставки (символьный шаблон)
            if (!string.IsNullOrWhiteSpace(_currentFilter.TitlePattern))
            {
                filtered = filtered.Where(e => e.Title.Contains(_currentFilter.TitlePattern, StringComparison.OrdinalIgnoreCase));
            }

            // Фильтр по имени искусствоведа (символьный шаблон)
            if (!string.IsNullOrWhiteSpace(_currentFilter.ExpertNamePattern))
            {
                filtered = filtered.Where(e => e.Expert.FullName.Contains(_currentFilter.ExpertNamePattern, StringComparison.OrdinalIgnoreCase));
            }

            // Фильтр по месту проведения (символьный шаблон)
            if (!string.IsNullOrWhiteSpace(_currentFilter.LocationPattern))
            {
                filtered = filtered.Where(e => e.Location != null &&
                    e.Location.Contains(_currentFilter.LocationPattern, StringComparison.OrdinalIgnoreCase));
            }

            // Фильтр по названию экспоната (символьный шаблон)
            if (!string.IsNullOrWhiteSpace(_currentFilter.ArtworkNamePattern))
            {
                filtered = filtered.Where(e => e.ExhibitionArtworks.Any(ea =>
                    ea.Artwork.Title.Contains(_currentFilter.ArtworkNamePattern, StringComparison.OrdinalIgnoreCase)));
            }

            // Фильтр по дате начала
            if (_currentFilter.StartDateFrom.HasValue)
            {
                filtered = filtered.Where(e => e.StartDate.ToDateTime(TimeOnly.MinValue) >= _currentFilter.StartDateFrom.Value);
            }
            if (_currentFilter.StartDateTo.HasValue)
            {
                filtered = filtered.Where(e => e.StartDate.ToDateTime(TimeOnly.MinValue) <= _currentFilter.StartDateTo.Value);
            }

            // Фильтр по дате окончания
            if (_currentFilter.EndDateFrom.HasValue)
            {
                filtered = filtered.Where(e => e.EndDate.ToDateTime(TimeOnly.MinValue) >= _currentFilter.EndDateFrom.Value);
            }
            if (_currentFilter.EndDateTo.HasValue)
            {
                filtered = filtered.Where(e => e.EndDate.ToDateTime(TimeOnly.MinValue) <= _currentFilter.EndDateTo.Value);
            }

            // Фильтр по цене
            if (_currentFilter.MinPrice.HasValue)
            {
                filtered = filtered.Where(e => e.TicketPrice >= _currentFilter.MinPrice);
            }
            if (_currentFilter.MaxPrice.HasValue)
            {
                filtered = filtered.Where(e => e.TicketPrice <= _currentFilter.MaxPrice);
            }

            // Фильтр по типу выставки
            if (_currentFilter.OnlyVirtual == true)
            {
                filtered = filtered.Where(e => e.IsVirtual == true);
            }
            if (_currentFilter.OnlyPhysical == true)
            {
                filtered = filtered.Where(e => e.IsVirtual == false);
            }

            // Сортировка по цене
            if (!string.IsNullOrEmpty(_currentFilter.PriceSortOrder))
            {
                if (_currentFilter.PriceSortOrder == "asc")
                {
                    filtered = filtered.OrderBy(e => e.TicketPrice ?? 0);
                }
                else if (_currentFilter.PriceSortOrder == "desc")
                {
                    filtered = filtered.OrderByDescending(e => e.TicketPrice ?? 0);
                }
            }
            else
            {
                filtered = filtered.OrderByDescending(e => e.StartDate);
            }

            ExhibitionsItemsControl.ItemsSource = filtered.Select(e => new ExhibitionViewModel
            {
                ExhibitionId = e.ExhibitionId,
                Title = e.Title,
                ShortDescription = e.ShortDescription,
                Location = e.Location,
                StartDate = e.StartDate,
                EndDate = e.EndDate,
                TicketPrice = e.TicketPrice,
                MaxVisitors = e.MaxVisitors,
                CoverImageUrl = e.CoverImageUrl,
                ExpertName = e.Expert?.FullName,
                ArtworksCount = e.ExhibitionArtworks.Count,
                IsVirtual = e.IsVirtual
            }).ToList();
        }

        private void UpdateFilterFromUI()
        {
            if (!_isFiltersInitialized) return;

            _currentFilter.TitlePattern = TitleFilterTextBox.Text;
            _currentFilter.ExpertNamePattern = ExpertFilterTextBox.Text;
            _currentFilter.LocationPattern = LocationFilterTextBox.Text;
            _currentFilter.ArtworkNamePattern = ArtworkFilterTextBox.Text;

            _currentFilter.StartDateFrom = StartDateFromPicker.SelectedDate;
            _currentFilter.StartDateTo = StartDateToPicker.SelectedDate;
            _currentFilter.EndDateFrom = EndDateFromPicker.SelectedDate;
            _currentFilter.EndDateTo = EndDateToPicker.SelectedDate;

            _currentFilter.MinPrice = decimal.TryParse(MinPriceTextBox.Text, out decimal minPrice) ? minPrice : (decimal?)null;
            _currentFilter.MaxPrice = decimal.TryParse(MaxPriceTextBox.Text, out decimal maxPrice) ? maxPrice : (decimal?)null;

            // Сортировка по цене
            if (PriceSortComboBox.SelectedIndex == 1)
                _currentFilter.PriceSortOrder = "asc";
            else if (PriceSortComboBox.SelectedIndex == 2)
                _currentFilter.PriceSortOrder = "desc";
            else
                _currentFilter.PriceSortOrder = null;

            _currentFilter.OnlyVirtual = VirtualExhibitionCheckBox.IsChecked;
            _currentFilter.OnlyPhysical = PhysicalExhibitionCheckBox.IsChecked;
        }

        private void Filter_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (!_isFiltersInitialized) return;
            UpdateFilterFromUI();
            ApplyFilters();
        }

        private void DateFilter_Changed(object sender, SelectionChangedEventArgs e)
        {
            if (!_isFiltersInitialized) return;
            UpdateFilterFromUI();
            ApplyFilters();
        }

        private void Filter_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!_isFiltersInitialized) return;
            UpdateFilterFromUI();
            ApplyFilters();
        }

        private void Filter_Checked(object sender, RoutedEventArgs e)
        {
            if (!_isFiltersInitialized) return;

            // Гарантируем, что только один чекбокс выбран
            if (sender == VirtualExhibitionCheckBox && VirtualExhibitionCheckBox.IsChecked == true)
            {
                PhysicalExhibitionCheckBox.IsChecked = false;
            }
            else if (sender == PhysicalExhibitionCheckBox && PhysicalExhibitionCheckBox.IsChecked == true)
            {
                VirtualExhibitionCheckBox.IsChecked = false;
            }

            UpdateFilterFromUI();
            ApplyFilters();
        }

        private void ResetFilters_Click(object sender, RoutedEventArgs e)
        {
            if (!_isFiltersInitialized) return;

            TitleFilterTextBox.Text = "";
            ExpertFilterTextBox.Text = "";
            LocationFilterTextBox.Text = "";
            ArtworkFilterTextBox.Text = "";
            StartDateFromPicker.SelectedDate = null;
            StartDateToPicker.SelectedDate = null;
            EndDateFromPicker.SelectedDate = null;
            EndDateToPicker.SelectedDate = null;
            MinPriceTextBox.Text = "";
            MaxPriceTextBox.Text = "";
            PriceSortComboBox.SelectedIndex = 0;
            VirtualExhibitionCheckBox.IsChecked = false;
            PhysicalExhibitionCheckBox.IsChecked = false;

            _currentFilter = new ExhibitionFilter();
            ApplyFilters();
        }

        private void FilterButton_Click(object sender, RoutedEventArgs e)
        {
            FilterPanel.Visibility = FilterPanel.Visibility == Visibility.Visible
                ? Visibility.Collapsed
                : Visibility.Visible;
        }

        private void DecimalValidationTextBox(object sender, TextCompositionEventArgs e)
        {
            var textBox = sender as TextBox;
            if (textBox == null) return;

            var fullText = textBox.Text + e.Text;
            e.Handled = !decimal.TryParse(fullText, out _);
        }

        // Остальные методы остаются без изменений...
        private void ExhibitionImage_Loaded(object sender, RoutedEventArgs e)
        {
            if (sender is Image image && image.DataContext is ExhibitionViewModel exhibition)
            {
                SetImageSource(image, exhibition.CoverImageUrl);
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

            if (File.Exists(imagePath))
                return imagePath;

            string projectRoot = Directory.GetParent(AppDomain.CurrentDomain.BaseDirectory).Parent.Parent.Parent.FullName;

            string[] possiblePaths =
            {
                Path.Combine(projectRoot, "Pictures", "Exhibitions", fileName),
                Path.Combine(projectRoot, "Pictures", "Content", fileName),
                Path.Combine("Pictures", "Exhibitions", fileName),
                @"C:\Users\kseni\Desktop\Kursovaya\ArtGallery\Pictures\Exhibitions\" + fileName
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
            string[] defaultPaths =
            {
                Path.Combine("Pictures", "Системки", "default_exhibition.png"),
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

        private void SearchTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (_allExhibitions == null) return;

            var searchText = SearchTextBox.Text.ToLower();
            if (string.IsNullOrWhiteSpace(searchText) || searchText == "поиск выставок...")
            {
                ApplyFilters();
            }
            else
            {
                var filtered = _allExhibitions
                    .Where(e => e.Title.ToLower().Contains(searchText) ||
                               (e.ShortDescription != null && e.ShortDescription.ToLower().Contains(searchText)) ||
                               (e.Location != null && e.Location.ToLower().Contains(searchText)) ||
                               (e.Description != null && e.Description.ToLower().Contains(searchText)) ||
                               (e.Expert != null && e.Expert.FullName.ToLower().Contains(searchText)))
                    .Select(e => new ExhibitionViewModel
                    {
                        ExhibitionId = e.ExhibitionId,
                        Title = e.Title,
                        ShortDescription = e.ShortDescription,
                        Location = e.Location,
                        StartDate = e.StartDate,
                        EndDate = e.EndDate,
                        TicketPrice = e.TicketPrice,
                        MaxVisitors = e.MaxVisitors,
                        CoverImageUrl = e.CoverImageUrl,
                        ExpertName = e.Expert?.FullName,
                        ArtworksCount = e.ExhibitionArtworks.Count,
                        IsVirtual = e.IsVirtual
                    }).ToList();

                ExhibitionsItemsControl.ItemsSource = filtered;
            }
        }

        private void ProfileButton_Click(object sender, RoutedEventArgs e)
        {
            if (Application.CurrentUser == null)
            {
                var authWindow = new Authorization();
                authWindow.Show();
                this.Close();
            }
            else
            {
                var profileWindow = new UserProfile();
                profileWindow.Show();
                this.Close();
            }
        }

        private void SearchTextBox_GotFocus(object sender, RoutedEventArgs e)
        {
            if (SearchTextBox.Text == "Поиск выставок...")
            {
                SearchTextBox.Text = "";
            }
        }

        private void SearchTextBox_LostFocus(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(SearchTextBox.Text))
            {
                SearchTextBox.Text = "Поиск выставок...";
            }
        }

        private void ExhibitionBlock_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (sender is Border border && border.DataContext is ExhibitionViewModel exhibition)
            {
                OpenExhibitionDetails(exhibition.ExhibitionId);
            }
        }

        private void OpenExhibitionDetails(int exhibitionId)
        {
            var exhibitionDetailWindow = new ExhibitionDetailWindow(exhibitionId);
            exhibitionDetailWindow.Show();
        }

        private void MainGalleryWindow_Click(object sender, RoutedEventArgs e)
        {
            var mainWindow = new MainGallery();
            mainWindow.Show();
            this.Close();
        }

        // Обновленный вспомогательный класс для отображения данных
        public class ExhibitionViewModel
        {
            public int ExhibitionId { get; set; }
            public string Title { get; set; }
            public string ShortDescription { get; set; }
            public string Location { get; set; }
            public DateOnly StartDate { get; set; }
            public DateOnly EndDate { get; set; }
            public decimal? TicketPrice { get; set; }
            public int? MaxVisitors { get; set; }
            public string CoverImageUrl { get; set; }
            public string ExpertName { get; set; }
            public int ArtworksCount { get; set; }
            public bool? IsVirtual { get; set; }

            public string DateRange => $"{StartDate:dd.MM.yyyy} - {EndDate:dd.MM.yyyy}";
            public string VisitorInfo => MaxVisitors.HasValue ? $"(макс. {MaxVisitors} посет.)" : "";
            public string ExhibitionType => IsVirtual == true ? "Виртуальная" : "Очная";
        }
    }
}