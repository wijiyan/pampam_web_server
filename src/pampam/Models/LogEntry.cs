using System;
using System.Windows.Media;
using Brush = System.Windows.Media.Brush;
using Color = System.Windows.Media.Color;

namespace Pampam.Models
{
    public class LogEntry
    {
        public DateTime Timestamp { get; set; } = DateTime.Now;
        public string Source { get; set; } = "SYSTEM";
        public string Level { get; set; } = "INFO";
        public string Message { get; set; } = string.Empty;

        public string TimeString => Timestamp.ToString("HH:mm:ss");

        public Brush LevelBrush => Level switch
        {
            "SUCCESS" => new SolidColorBrush(Color.FromRgb(52, 211, 153)), // Emerald
            "WARN" => new SolidColorBrush(Color.FromRgb(251, 191, 36)),    // Amber
            "ERROR" => new SolidColorBrush(Color.FromRgb(251, 113, 133)),  // Rose
            _ => new SolidColorBrush(Color.FromRgb(148, 163, 184))         // Slate
        };

        public Brush SourceBrush => Source.ToUpper() switch
        {
            "NGINX" => new SolidColorBrush(Color.FromRgb(52, 211, 153)),
            "PHP" or "PHP-CGI" => new SolidColorBrush(Color.FromRgb(129, 140, 248)),
            "MYSQL" => new SolidColorBrush(Color.FromRgb(56, 189, 248)),
            _ => new SolidColorBrush(Color.FromRgb(168, 85, 247))
        };
    }
}
