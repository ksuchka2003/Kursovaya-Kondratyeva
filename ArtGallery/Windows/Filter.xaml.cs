using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace ArtGallery.Windows
{
    
    /// <summary>
    /// Логика взаимодействия для Filter.xaml
    /// </summary>
    public partial class Filter : Window
    {
            
        private string selectedColor = "нет";

        public Filter CurrentFilters { get; private set; }
        public Filter()
        {
            InitializeComponent();
            InitializeSliders();
            CurrentFilters = new Filter();
        }
        private void InitializeSliders()
        {
            // Инициализация слайдеров
            WidthSlider.ValueChanged += Slider_ValueChanged;
            HeightSlider.ValueChanged += Slider_ValueChanged;
        }

        private void Slider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            // Обновление текстовых значений слайдеров
            WidthValueText.Text = $"{WidthSlider.Value:F0} см";
            HeightValueText.Text = $"{HeightSlider.Value:F0} см";
        }

        private void ColorButton_Click(object sender, RoutedEventArgs e)
        {
            var button = (Button)sender;
            selectedColor = button.Tag.ToString();
            SelectedColorText.Text = $"Выбран цвет: {selectedColor}";

            // Сброс выделения у всех кнопок
            foreach (var child in ColorPanel.Children)
            {
                if (child is Button colorButton)
                {
                    colorButton.BorderBrush = Brushes.Gray;
                    colorButton.BorderThickness = new Thickness(2);
                }
            }

            // Выделение выбранной кнопки
            button.BorderBrush = Brushes.Gold;
            button.BorderThickness = new Thickness(3);
        }

        private void ApplyFiltersButton_Click(object sender, RoutedEventArgs e)
        {
            // Сбор всех параметров фильтрации
            CurrentFilters = new Filter
            {
                Title = TitleTextBox.Text.Trim(),
                Artist = ArtistComboBox.SelectedIndex > 0 ? ((ComboBoxItem)ArtistComboBox.SelectedItem).Content.ToString() : null,
                MaxWidth = (int)WidthSlider.Value,
                MaxHeight = (int)HeightSlider.Value,
                Color = selectedColor != "нет" ? selectedColor : null,
                YearFrom = ParseInt(YearFromTextBox.Text),
                YearTo = ParseInt(YearToTextBox.Text),
                PriceFrom = ParseDecimal(PriceFromTextBox.Text),
                PriceTo = ParseDecimal(PriceToTextBox.Text)
            };

            // Сбор стилей
            if (StyleRenaissance.IsChecked == true) CurrentFilters.Styles.Add("Ренессанс");
            if (StyleImpressionism.IsChecked == true) CurrentFilters.Styles.Add("Импрессионизм");
            if (StyleCubism.IsChecked == true) CurrentFilters.Styles.Add("Кубизм");
            if (StyleSurrealism.IsChecked == true) CurrentFilters.Styles.Add("Сюрреализм");
            if (StyleAbstract.IsChecked == true) CurrentFilters.Styles.Add("Абстракционизм");
            if (StyleModern.IsChecked == true) CurrentFilters.Styles.Add("Современное искусство");
            if (StyleExpressionism.IsChecked == true) CurrentFilters.Styles.Add("Экспрессионизм");
            if (StyleBaroque.IsChecked == true) CurrentFilters.Styles.Add("Барокко");

            // Сбор жанров
            if (GenrePortrait.IsChecked == true) CurrentFilters.Genres.Add("Портрет");
            if (GenreLandscape.IsChecked == true) CurrentFilters.Genres.Add("Пейзаж");
            if (GenreStillLife.IsChecked == true) CurrentFilters.Genres.Add("Натюрморт");
            if (GenreAbstract.IsChecked == true) CurrentFilters.Genres.Add("Абстракция");
            if (GenreMarina.IsChecked == true) CurrentFilters.Genres.Add("Марина");
            if (GenreHistorical.IsChecked == true) CurrentFilters.Genres.Add("Исторический");
            if (GenreMythological.IsChecked == true) CurrentFilters.Genres.Add("Мифологический");
            if (GenreBattle.IsChecked == true) CurrentFilters.Genres.Add("Батальный");

            DialogResult = true;
            Close();
        }

        private void ResetFiltersButton_Click(object sender, RoutedEventArgs e)
        {
            // Сброс всех фильтров
            TitleTextBox.Text = "";
            ArtistComboBox.SelectedIndex = 0;

            // Сброс чекбоксов стилей
            StyleRenaissance.IsChecked = false;
            StyleImpressionism.IsChecked = false;
            StyleCubism.IsChecked = false;
            StyleSurrealism.IsChecked = false;
            StyleAbstract.IsChecked = false;
            StyleModern.IsChecked = false;
            StyleExpressionism.IsChecked = false;
            StyleBaroque.IsChecked = false;

            // Сброс чекбоксов жанров
            GenrePortrait.IsChecked = false;
            GenreLandscape.IsChecked = false;
            GenreStillLife.IsChecked = false;
            GenreAbstract.IsChecked = false;
            GenreMarina.IsChecked = false;
            GenreHistorical.IsChecked = false;
            GenreMythological.IsChecked = false;
            GenreBattle.IsChecked = false;

            // Сброс слайдеров
            WidthSlider.Value = 300;
            HeightSlider.Value = 300;

            // Сброс цвета
            selectedColor = "нет";
            SelectedColorText.Text = "Выбран цвет: нет";
            foreach (var child in ColorPanel.Children)
            {
                if (child is Button colorButton)
                {
                    colorButton.BorderBrush = Brushes.Gray;
                    colorButton.BorderThickness = new Thickness(2);
                }
            }

            // Сброс года и цены
            YearFromTextBox.Text = "";
            YearToTextBox.Text = "";
            PriceFromTextBox.Text = "";
            PriceToTextBox.Text = "";
        }

        private int? ParseInt(string text)
        {
            if (int.TryParse(text, out int result))
                return result;
            return null;
        }

        private decimal? ParseDecimal(string text)
        {
            if (decimal.TryParse(text, out decimal result))
                return result;
            return null;
        }
    }

    public partial class Filter
    {
        public string Title { get; set; }
        public string Artist { get; set; }
        public int MaxWidth { get; set; } = 300;
        public int MaxHeight { get; set; } = 300;
        public string Color { get; set; }
        public int? YearFrom { get; set; }
        public int? YearTo { get; set; }
        public decimal? PriceFrom { get; set; }
        public decimal? PriceTo { get; set; }
        public List<string> Styles { get; set; } = new List<string>();
        public List<string> Genres { get; set; } = new List<string>();

        public bool HasFilters()
        {
            return !string.IsNullOrEmpty(Title) ||
                   !string.IsNullOrEmpty(Artist) ||
                   MaxWidth < 300 ||
                   MaxHeight < 300 ||
                   !string.IsNullOrEmpty(Color) ||
                   YearFrom.HasValue ||
                   YearTo.HasValue ||
                   PriceFrom.HasValue ||
                   PriceTo.HasValue ||
                   Styles.Count > 0 ||
                   Genres.Count > 0;
        }
    }
}
