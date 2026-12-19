using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Media;
using Brush = System.Windows.Media.Brush;
using Color = System.Windows.Media.Color;

namespace Pampam.Models
{
    public enum ServiceStatus
    {
        Stopped,
        Starting,
        Running,
        Stopping,
        Error
    }

    public class ServiceItem : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged;

        private bool SetField<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
        {
            if (!Equals(field, value))
            {
                field = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
                return true;
            }
            return false;
        }

        public string Id { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Subtitle { get; set; } = string.Empty;
        public string ConfigFile { get; set; } = string.Empty;
        public string LogFolder { get; set; } = string.Empty;
        public string RootFolder { get; set; } = string.Empty;
        public string AdminUrl { get; set; } = string.Empty;

        private int _port;
        public int Port
        {
            get => _port;
            set => SetField(ref _port, value);
        }

        private ServiceStatus _status = ServiceStatus.Stopped;
        public ServiceStatus Status
        {
            get => _status;
            set
            {
                if (SetField(ref _status, value))
                {
                    PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(StatusText)));
                    PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(StatusBrush)));
                    PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(StatusGlowBrush)));
                    PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsRunning)));
                    PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CanStart)));
                    PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CanStop)));
                    PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CanRestart)));
                    PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(ActionButtonText)));
                    PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(ActionButtonBrush)));
                }
            }
        }

        private bool _isPortListening;
        public bool IsPortListening
        {
            get => _isPortListening;
            set
            {
                if (SetField(ref _isPortListening, value))
                {
                    PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(PortStatusText)));
                    PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(PortStatusBrush)));
                }
            }
        }

        private string _pidList = "-";
        public string PidList
        {
            get => _pidList;
            set => SetField(ref _pidList, value);
        }

        private double _cpuPercent;
        public double CpuPercent
        {
            get => _cpuPercent;
            set
            {
                if (SetField(ref _cpuPercent, value))
                {
                    PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CpuDisplay)));
                }
            }
        }

        public string CpuDisplay => Status == ServiceStatus.Running ? $"{CpuPercent:F1}%" : "-";

        private double _memoryMb;
        public double MemoryMb
        {
            get => _memoryMb;
            set
            {
                if (SetField(ref _memoryMb, value))
                {
                    PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(MemoryDisplay)));
                }
            }
        }

        public string MemoryDisplay => Status == ServiceStatus.Running ? $"{MemoryMb:F1} MB" : "-";

        private string _uptimeDisplay = "-";
        public string UptimeDisplay
        {
            get => _uptimeDisplay;
            set => SetField(ref _uptimeDisplay, value);
        }

        public DateTime? StartTime { get; set; }

        public bool IsRunning => Status == ServiceStatus.Running;
        public bool CanStart => Status == ServiceStatus.Stopped || Status == ServiceStatus.Error;
        public bool CanStop => Status == ServiceStatus.Running;
        public bool CanRestart => Status == ServiceStatus.Running;

        public string StatusText => Status switch
        {
            ServiceStatus.Running => "RUNNING",
            ServiceStatus.Starting => "STARTING",
            ServiceStatus.Stopping => "STOPPING",
            ServiceStatus.Error => "ERROR",
            _ => "STOPPED"
        };

        public Brush StatusBrush => Status switch
        {
            ServiceStatus.Running => new SolidColorBrush(Color.FromRgb(52, 211, 153)), // Green
            ServiceStatus.Starting or ServiceStatus.Stopping => new SolidColorBrush(Color.FromRgb(251, 191, 36)), // Yellow
            ServiceStatus.Error => new SolidColorBrush(Color.FromRgb(244, 63, 94)), // Red
            _ => new SolidColorBrush(Color.FromRgb(100, 116, 139)) // Slate gray
        };

        public Brush StatusGlowBrush => Status switch
        {
            ServiceStatus.Running => new SolidColorBrush(Color.FromArgb(40, 16, 185, 129)),
            ServiceStatus.Starting or ServiceStatus.Stopping => new SolidColorBrush(Color.FromArgb(40, 245, 158, 11)),
            ServiceStatus.Error => new SolidColorBrush(Color.FromArgb(40, 244, 63, 94)),
            _ => new SolidColorBrush(Color.FromArgb(20, 255, 255, 255))
        };

        public string ActionButtonText => Status switch
        {
            ServiceStatus.Running => "Stop",
            ServiceStatus.Starting => "Starting...",
            ServiceStatus.Stopping => "Stopping...",
            _ => "Start"
        };

        public Brush ActionButtonBrush => Status switch
        {
            ServiceStatus.Running => new SolidColorBrush(Color.FromRgb(239, 68, 68)), // Red stop
            _ => new SolidColorBrush(Color.FromRgb(16, 185, 129)) // Green start
        };

        public string PortStatusText => IsPortListening ? "Listening" : (Status == ServiceStatus.Running ? "Binding..." : "Inactive");

        public Brush PortStatusBrush => IsPortListening
            ? new SolidColorBrush(Color.FromRgb(52, 211, 153))
            : new SolidColorBrush(Color.FromRgb(148, 163, 184));
    }
}
