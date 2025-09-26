using ArtGallery.Data;
using ArtGallery.Data.Models;
using ArtGallery.Windows.Expert;
using Microsoft.EntityFrameworkCore;
using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Application = ArtGallery.Data.Application;

namespace ArtGallery.Windows
{
    public partial class ExpertProfileWindow : Window
    {
        private readonly ApplicationDbContext _context;
        private ExpertProfile _expert;
        private int _expertUserId;

        public ExpertProfileWindow(int expertUserId)
        {
            InitializeComponent();
            _context = new ApplicationDbContext();
            _expertUserId = expertUserId;
            Loaded += ExpertProfileWindow_Loaded;
            Application.ExpertUpdated += Application_ExpertUpdated;
        }

        private async void ExpertProfileWindow_Loaded(object sender, RoutedEventArgs e)
        {
            try
            {
                await ReloadAllData();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки данных искусствоведа: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async Task ReloadAllData()
        {
            try
            {
                _context.ChangeTracker.Clear();
                await LoadExpertData();
                await LoadExpertExhibitions();
                UpdateExpertInfo();
                LoadExpertAvatar();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка обновления данных: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async Task LoadExpertData()
        {
            _expert = await _context.ExpertProfiles
                .Include(e => e.User)
                .FirstOrDefaultAsync(e => e.UserId == _expertUserId);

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
                .Where(e => e.ExpertId == _expert.ExpertId)
                .OrderByDescending(e => e.CreatedAt)
                .ToListAsync();

            ExhibitionsItemsControl.ItemsSource = exhibitions;
            NoExhibitionsText.Visibility = exhibitions.Any() ? Visibility.Collapsed : Visibility.Visible;
        }

        private void UpdateExpertInfo()
        {
            if (_expert == null) return;

            ExpertNameText.Text = _expert.FullName;
            StatusText.Text = !string.IsNullOrEmpty(_expert.Status) ? $"Статус: {_expert.Status}" : "";

            SpecializationText.Text = !string.IsNullOrEmpty(_expert.Specialization)
                ? $"Специализация: {_expert.Specialization}" : "";

            ExperienceText.Text = _expert.ExperienceYears.HasValue
                ? $"Опыт работы: {_expert.ExperienceYears} лет" : "";

            EducationText.Text = !string.IsNullOrEmpty(_expert.Education)
                ? $"Образование: {_expert.Education}" : "";

            BioText.Text = !string.IsNullOrEmpty(_expert.Bio)
                ? _expert.Bio : "Биография не указана";

            CredentialsText.Text = !string.IsNullOrEmpty(_expert.Credentials)
                ? $"Квалификация: {_expert.Credentials}" : "";
        }

        private void ExhibitionImage_Loaded(object sender, RoutedEventArgs e)
        {
            if (sender is Image image && image.DataContext is Exhibition exhibition)
            {
                // Загружаем реальное изображение выставки вместо дефолтного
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
            if (File.Exists(imagePath)) return imagePath;

            string projectRoot = Directory.GetParent(AppDomain.CurrentDomain.BaseDirectory).Parent.Parent.Parent.FullName;

            string[] possiblePaths =
            {
                Path.Combine(projectRoot, "Pictures", "Avatars", fileName),
                Path.Combine(projectRoot, "Pictures", "Experts", fileName),
                Path.Combine(projectRoot, "Pictures", "Content", fileName),
                Path.Combine("Pictures", "Avatars", fileName),
                @"C:\Users\kseni\Desktop\Kursovaya\ArtGallery\Pictures\Avatars\" + fileName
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
                Path.Combine("Pictures", "Системки", "default_avatar.png"),
                Path.Combine("Pictures", "Системки", "default.png"),
                @"C:\Users\kseni\Desktop\Kursovaya\ArtGallery\Pictures\Системки\default_avatar.png"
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

        private void SetDefaultExhibitionImage(Image image)
        {
            string[] defaultPaths =
            {
                Path.Combine("Pictures", "Системки", "exhibition_default.png"),
                Path.Combine("Pictures", "Системки", "default.png"),
                @"C:\Users\kseni\Desktop\Kursovaya\ArtGallery\Pictures\Системки\exhibition_default.png"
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
            SetDefaultImage(image);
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

        private async void ExhibitionBlock_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (sender is FrameworkElement element && element.DataContext is Exhibition exhibition)
            {
                var editWindow = new AddExhibitionWindow(true, exhibition.ExhibitionId);
                if (editWindow.ShowDialog() == true)
                {
                    await ReloadAllData();
                }
            }
        }

        private async void CreateExhibitionButton_Click(object sender, RoutedEventArgs e)
        {
            var addWindow = new AddExhibitionWindow();
            if (addWindow.ShowDialog() == true)
            {
                await ReloadAllData();
            }
        }

        private void EditProfileButton_Click(object sender, RoutedEventArgs e)
        {
            var editWindow = new EditExpertProfileWindow();
            editWindow.Owner = this;
            if (editWindow.ShowDialog() == true)
            {
                // Данные обновляются через событие
            }
        }

        private void MyExhibitionsButton_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show("Функция просмотра выставок в разработке", "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void ReviewArtworksButton_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show("Функция обзора работ в разработке", "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void AnalyticsButton_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show("Функция аналитики в разработке", "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private async void Application_ExpertUpdated(object sender, int expertId)
        {
            if (_expert != null && _expert.ExpertId == expertId)
            {
                await Dispatcher.Invoke(async () =>
                {
                    await ReloadAllData();
                });
            }
        }

        private void Window_Closed(object sender, EventArgs e)
        {
            Application.ExpertUpdated -= Application_ExpertUpdated;
        }
    }
}