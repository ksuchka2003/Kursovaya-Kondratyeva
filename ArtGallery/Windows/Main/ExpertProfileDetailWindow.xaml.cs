using ArtGallery.Data;
using ArtGallery.Data.Models;
using ArtGallery.Windows.Main;
using Microsoft.EntityFrameworkCore;
using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace ArtGallery.Windows
{
    public partial class ExpertProfileDetailWindow : Window
    {
        private readonly ApplicationDbContext _context;
        private ExpertProfile _expert;

        public ExpertProfileDetailWindow(int expertId)
        {
            InitializeComponent();
            _context = new ApplicationDbContext();
            ExpertId = expertId;
            Loaded += ExpertProfileDetailWindow_Loaded;
        }

        public int ExpertId { get; }

        private async void ExpertProfileDetailWindow_Loaded(object sender, RoutedEventArgs e)
        {
            try
            {
                await LoadExpertData();
                await LoadExpertExhibitions();
                UpdateExpertInfo();
                LoadExpertAvatar();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки данных искусствоведа: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                Close();
            }
        }

        private async Task LoadExpertData()
        {
            _expert = await _context.ExpertProfiles
                .Include(e => e.User)
                .FirstOrDefaultAsync(e => e.ExpertId == ExpertId);

            if (_expert == null)
            {
                MessageBox.Show("Искусствовед не найден", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                Close();
            }
        }

        private void LoadExpertAvatar()
        {
            if (_expert == null) return;
            SetImageSource(ExpertAvatarImage, _expert.PhotoUrl);
        }

        private async Task LoadExpertExhibitions()
        {
            if (_expert == null) return;

            var exhibitions = await _context.Exhibitions
                .Include(e => e.Expert)
                .Where(e => e.ExpertId == _expert.ExpertId && e.IsPublished == true)
                .OrderByDescending(e => e.CreatedAt)
                .ToListAsync();

            ExhibitionsItemsControl.ItemsSource = exhibitions;
            NoExhibitionsText.Visibility = exhibitions.Any() ? Visibility.Collapsed : Visibility.Visible;
        }

        private void UpdateExpertInfo()
        {
            if (_expert == null) return;

            // Основная информация
            ExpertNameText.Text = _expert.FullName;

            SpecializationText.Text = !string.IsNullOrEmpty(_expert.Specialization) ?
                $"Специализация: {_expert.Specialization}" : "Специализация не указана";

            ExperienceText.Text = _expert.ExperienceYears.HasValue ?
                $"Опыт: {_expert.ExperienceYears} лет" : "Опыт не указан";

            CredentialsText.Text = !string.IsNullOrEmpty(_expert.Credentials) ?
                $"Квалификация: {_expert.Credentials}" : "Квалификация не указана";

            EducationText.Text = !string.IsNullOrEmpty(_expert.Education) ?
                $"Образование: {_expert.Education}" : "Образование не указано";

            StatusText.Text = !string.IsNullOrEmpty(_expert.Status) ?
                $"Статус: {_expert.Status}" : "Статус не указан";

            BioText.Text = !string.IsNullOrEmpty(_expert.Bio) ?
                _expert.Bio : "Биография не указана";

            // Детальная информация
            SpecializationDetailText.Text = !string.IsNullOrEmpty(_expert.Specialization) ?
                _expert.Specialization : "Специализация не указана";

            EducationDetailText.Text = !string.IsNullOrEmpty(_expert.Education) ?
                _expert.Education : "Образование не указано";

            ExperienceDetailText.Text = _expert.ExperienceYears.HasValue ?
                $"{_expert.ExperienceYears} лет" : "Не указано";

            // Статус профиля
            ApprovalStatusText.Text = _expert.ApprovedAt.HasValue ?
                "✅ Одобрен" : "⏳ Ожидает модерации";

            ApprovalDateText.Text = _expert.ApprovedAt.HasValue ?
                _expert.ApprovedAt.Value.ToString("dd.MM.yyyy") : "";

            CreatedAtText.Text = _expert.CreatedAt.ToString("dd.MM.yyyy HH:mm");
        }

        private void ExhibitionBlock_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (sender is FrameworkElement element && element.DataContext is Exhibition exhibition)
            {
                var detailWindow = new ExhibitionDetailWindow(exhibition.ExhibitionId);
                detailWindow.Show();
            }
        }

        private void ExhibitionImage_Loaded(object sender, RoutedEventArgs e)
        {
            if (sender is Image image && image.DataContext is Exhibition exhibition)
            {
                SetImageSource(image, exhibition.CoverImageUrl);
            }
        }

        #region Вспомогательные методы для работы с изображениями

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
                Path.Combine(projectRoot, "Pictures", "Expert", fileName),
                Path.Combine(projectRoot, "Pictures", "Avatars", fileName),
                Path.Combine("Pictures", "Content", fileName),
                @"C:\Users\kseni\Desktop\Kursovaya\ArtGallery\Pictures\Content\" + fileName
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

        #endregion

        protected override void OnClosed(EventArgs e)
        {
            _context?.Dispose();
            base.OnClosed(e);
        }
    }
}