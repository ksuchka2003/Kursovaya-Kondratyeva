using ArtGallery.Data;
using ArtGallery.Data.Models;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace ArtGallery.Windows
{
    public partial class SelectArtworksWindow : Window
    {
        private readonly ApplicationDbContext _context;
        public List<Artwork> SelectedArtworks { get; private set; }
        private List<Artwork> _allArtworks;

        public SelectArtworksWindow(List<Artwork> initiallySelectedArtworks)
        {
            InitializeComponent();
            _context = new ApplicationDbContext();
            SelectedArtworks = new List<Artwork>(initiallySelectedArtworks);
            Loaded += SelectArtworksWindow_Loaded;
        }

        private async void SelectArtworksWindow_Loaded(object sender, RoutedEventArgs e)
        {
            try
            {
                await LoadArtworks();
                ArtworksListBox.ItemsSource = _allArtworks;
                UpdateSelectionInfo();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки картин: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async Task LoadArtworks()
        {
            _allArtworks = await _context.Artworks
                .Include(a => a.Artist)
                .Where(a => a.CanBeExhibited == true)
                .OrderByDescending(a => a.CreatedAt)
                .ToListAsync();
        }

        private void UpdateSelectionInfo()
        {
            SelectedCountText.Text = $"Выбрано: {SelectedArtworks.Count}";
        }

        private void SelectButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = true;
            Close();
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }

        private void CheckBox_Checked(object sender, RoutedEventArgs e)
        {
            if (sender is CheckBox checkBox && checkBox.DataContext is Artwork artwork)
            {
                if (!SelectedArtworks.Any(a => a.ArtworkId == artwork.ArtworkId))
                {
                    SelectedArtworks.Add(artwork);
                }
                UpdateSelectionInfo();
            }
        }

        private void CheckBox_Unchecked(object sender, RoutedEventArgs e)
        {
            if (sender is CheckBox checkBox && checkBox.DataContext is Artwork artwork)
            {
                var artworkToRemove = SelectedArtworks.FirstOrDefault(a => a.ArtworkId == artwork.ArtworkId);
                if (artworkToRemove != null)
                {
                    SelectedArtworks.Remove(artworkToRemove);
                }
                UpdateSelectionInfo();
            }
        }

        private void ArtworksListBox_Loaded(object sender, RoutedEventArgs e)
        {
            // Устанавливаем начальное состояние чекбоксов
            foreach (var item in ArtworksListBox.Items)
            {
                if (item is Artwork artwork)
                {
                    var container = ArtworksListBox.ItemContainerGenerator.ContainerFromItem(item) as ListBoxItem;
                    if (container != null)
                    {
                        var checkBox = FindVisualChild<CheckBox>(container);
                        if (checkBox != null)
                        {
                            checkBox.IsChecked = SelectedArtworks.Any(a => a.ArtworkId == artwork.ArtworkId);
                        }
                    }
                }
            }
        }

        private T FindVisualChild<T>(DependencyObject parent) where T : DependencyObject
        {
            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
            {
                var child = VisualTreeHelper.GetChild(parent, i);
                if (child is T result)
                    return result;

                var descendant = FindVisualChild<T>(child);
                if (descendant != null)
                    return descendant;
            }
            return null;
        }
    }
}