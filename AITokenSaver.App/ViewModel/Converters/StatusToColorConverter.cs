using AITokenSaver.App.Models;
using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;

namespace AITokenSaver.App.ViewModel.Converters
{
    public class StatusToColorConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is ProjectModel project)
            {
                if (!project.IsWatcherActive)
                    return new SolidColorBrush(Color.FromRgb(149, 165, 166));

                return project.Status switch
                {
                    "indexed" => new SolidColorBrush(Color.FromRgb(46, 204, 113)),
                    "indexing" => new SolidColorBrush(Color.FromRgb(241, 196, 15)),
                    _ => new SolidColorBrush(Color.FromRgb(149, 165, 166)),
                };
            }

            string status = value?.ToString() ?? "none";
            return status switch
            {
                "indexed" => new SolidColorBrush(Color.FromRgb(46, 204, 113)),
                "indexing" => new SolidColorBrush(Color.FromRgb(241, 196, 15)),
                _ => new SolidColorBrush(Color.FromRgb(149, 165, 166)),
            };
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}