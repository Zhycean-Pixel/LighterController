using System.Windows.Media;

namespace WpfApp2.ViewModels
{
    public class LightChannelViewModel : ObservableObject
    {
        private int _brightness;
        private bool _isLightOn;

        public LightChannelViewModel(string name, char channelCode)
        {
            Name = name;
            ChannelCode = channelCode;
            Brightness = 100;
        }

        public string Name { get; }

        public char ChannelCode { get; }

        public int Brightness
        {
            get => _brightness;
            set
            {
                if (value < 0)
                    value = 0;

                if (value > 255)
                    value = 255;

                if (SetProperty(ref _brightness, value))
                {
                    OnPropertyChanged(nameof(CommandText));
                }
            }
        }

        public bool IsLightOn
        {
            get => _isLightOn;
            set
            {
                if (SetProperty(ref _isLightOn, value))
                {
                    OnPropertyChanged(nameof(StateText));
                    OnPropertyChanged(nameof(StateBrush));
                    OnPropertyChanged(nameof(ToggleText));
                }
            }
        }

        public string StateText => IsLightOn ? "● 已开启" : "● 已关闭";

        public Brush StateBrush => IsLightOn ? Brushes.Green : Brushes.Gray;

        public string ToggleText => IsLightOn ? "关闭" : "打开";

        public string CommandText => $"S{ChannelCode}{Brightness:0000}#";
    }
}