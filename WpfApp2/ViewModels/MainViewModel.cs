using System;
using System.Collections.ObjectModel;
using System.IO.Ports;
using System.Linq;
using System.Text;
using System.Windows.Media;
using WpfApp2.Commands;
using WpfApp2.Services;

namespace WpfApp2.ViewModels
{
    public class MainViewModel : ObservableObject
    {
        private readonly LightControllerService _lightService = new LightControllerService();

        private string? _selectedPort;
        private string _logText = "";
        private bool _isConnected;
        private bool _isAllLightOn;

        public MainViewModel()
        {
            PortList = new ObservableCollection<string>();
            Channels = new ObservableCollection<LightChannelViewModel>
            {
                new LightChannelViewModel("CH1", 'A'),
                new LightChannelViewModel("CH2", 'B'),
                new LightChannelViewModel("CH3", 'C'),
                new LightChannelViewModel("CH4", 'D')
            };

            RefreshPortCommand = new RelayCommand(RefreshPorts);
            OpenSerialCommand = new RelayCommand(OpenSerial);
            CloseSerialCommand = new RelayCommand(CloseSerial);

            WriteChannelCommand = new RelayCommand(WriteChannel);
            ToggleChannelCommand = new RelayCommand(ToggleChannel);

            WriteAllCommand = new RelayCommand(WriteAll);
            ReadAllCommand = new RelayCommand(ReadAll);
            ToggleAllLightCommand = new RelayCommand(ToggleAllLight);

            RefreshPorts();
        }

        public ObservableCollection<string> PortList { get; }

        public ObservableCollection<LightChannelViewModel> Channels { get; }

        public string? SelectedPort
        {
            get => _selectedPort;
            set => SetProperty(ref _selectedPort, value);
        }

        public bool IsConnected
        {
            get => _isConnected;
            set
            {
                if (SetProperty(ref _isConnected, value))
                {
                    OnPropertyChanged(nameof(ConnectStateText));
                    OnPropertyChanged(nameof(ConnectStateBrush));
                }
            }
        }

        public string ConnectStateText => IsConnected ? "已连接" : "未连接";

        public Brush ConnectStateBrush => IsConnected ? Brushes.LimeGreen : Brushes.Red;

        public string LogText
        {
            get => _logText;
            set => SetProperty(ref _logText, value);
        }

        public bool IsAllLightOn
        {
            get => _isAllLightOn;
            set
            {
                if (SetProperty(ref _isAllLightOn, value))
                {
                    OnPropertyChanged(nameof(LightToggleText));
                }
            }
        }

        public string LightToggleText => IsAllLightOn ? "关闭光源" : "打开光源";

        public RelayCommand RefreshPortCommand { get; }

        public RelayCommand OpenSerialCommand { get; }

        public RelayCommand CloseSerialCommand { get; }

        public RelayCommand WriteChannelCommand { get; }

        public RelayCommand ToggleChannelCommand { get; }

        public RelayCommand WriteAllCommand { get; }

        public RelayCommand ReadAllCommand { get; }

        public RelayCommand ToggleAllLightCommand { get; }

        private void RefreshPorts()
        {
            PortList.Clear();

            string[] ports = SerialPort.GetPortNames()
                                       .OrderBy(x => x)
                                       .ToArray();

            foreach (string port in ports)
            {
                PortList.Add(port);
            }

            if (PortList.Count > 0 && string.IsNullOrWhiteSpace(SelectedPort))
            {
                SelectedPort = PortList[0];
            }

            AddLog("刷新串口完成");
        }

        private void OpenSerial()
        {
            try
            {
                if (string.IsNullOrWhiteSpace(SelectedPort))
                {
                    AddLog("没有选择串口");
                    return;
                }

                _lightService.Open(SelectedPort);
                IsConnected = true;

                AddLog($"打开串口成功：{SelectedPort}");
            }
            catch (Exception ex)
            {
                IsConnected = false;
                AddLog($"打开串口失败：{ex.Message}");
            }
        }

        private void CloseSerial()
        {
            try
            {
                _lightService.Close();
                IsConnected = false;

                AddLog("关闭串口成功");
            }
            catch (Exception ex)
            {
                AddLog($"关闭串口失败：{ex.Message}");
            }
        }

        private void WriteChannel(object? parameter)
        {
            if (parameter is not LightChannelViewModel channel)
                return;

            try
            {
                string command = _lightService.BuildWriteCommand(channel.ChannelCode, channel.Brightness);
                string response = _lightService.SendCommand(command);

                channel.IsLightOn = channel.Brightness > 0;

                AddLog($"TX: {command}");
                AddLog($"RX: {response}");

                CheckAllLightState();
            }
            catch (Exception ex)
            {
                AddLog($"写入 {channel.Name} 失败：{ex.Message}");
            }
        }

        private void ToggleChannel(object? parameter)
        {
            if (parameter is not LightChannelViewModel channel)
                return;

            try
            {
                int targetBrightness;

                if (channel.IsLightOn)
                {
                    targetBrightness = 0;
                }
                else
                {
                    targetBrightness = channel.Brightness <= 0 ? 100 : channel.Brightness;
                }

                string command = _lightService.BuildWriteCommand(channel.ChannelCode, targetBrightness);
                string response = _lightService.SendCommand(command);

                channel.IsLightOn = targetBrightness > 0;

                AddLog($"TX: {command}");
                AddLog($"RX: {response}");

                CheckAllLightState();
            }
            catch (Exception ex)
            {
                AddLog($"切换 {channel.Name} 失败：{ex.Message}");
            }
        }

        private void WriteAll()
        {
            try
            {
                StringBuilder builder = new StringBuilder();

                foreach (LightChannelViewModel channel in Channels)
                {
                    string command = _lightService.BuildWriteCommand(channel.ChannelCode, channel.Brightness);
                    builder.Append(command);
                }

                string allCommand = builder.ToString();
                string response = _lightService.SendCommand(allCommand);

                foreach (LightChannelViewModel channel in Channels)
                {
                    channel.IsLightOn = channel.Brightness > 0;
                }

                AddLog($"TX: {allCommand}");
                AddLog($"RX: {response}");

                CheckAllLightState();
            }
            catch (Exception ex)
            {
                AddLog($"全部写入失败：{ex.Message}");
            }
        }

        private void ToggleAllLight()
        {
            try
            {
                StringBuilder builder = new StringBuilder();

                if (IsAllLightOn)
                {
                    foreach (LightChannelViewModel channel in Channels)
                    {
                        string command = _lightService.BuildWriteCommand(channel.ChannelCode, 0);
                        builder.Append(command);
                    }

                    string allOffCommand = builder.ToString();
                    string response = _lightService.SendCommand(allOffCommand);

                    foreach (LightChannelViewModel channel in Channels)
                    {
                        channel.IsLightOn = false;
                    }

                    IsAllLightOn = false;

                    AddLog($"TX: {allOffCommand}");
                    AddLog($"RX: {response}");
                }
                else
                {
                    foreach (LightChannelViewModel channel in Channels)
                    {
                        int brightness = channel.Brightness <= 0 ? 100 : channel.Brightness;
                        string command = _lightService.BuildWriteCommand(channel.ChannelCode, brightness);
                        builder.Append(command);
                    }

                    string allOnCommand = builder.ToString();
                    string response = _lightService.SendCommand(allOnCommand);

                    foreach (LightChannelViewModel channel in Channels)
                    {
                        channel.IsLightOn = true;
                    }

                    IsAllLightOn = true;

                    AddLog($"TX: {allOnCommand}");
                    AddLog($"RX: {response}");
                }
            }
            catch (Exception ex)
            {
                AddLog($"切换全部光源失败：{ex.Message}");
            }
        }

        private void ReadAll()
        {
            try
            {
                foreach (LightChannelViewModel channel in Channels)
                {
                    string command = _lightService.BuildReadCommand(channel.ChannelCode);
                    string response = _lightService.SendCommand(command);

                    AddLog($"TX: {command}");
                    AddLog($"RX: {response}");

                    TryParseBrightness(channel, response);
                }

                CheckAllLightState();
            }
            catch (Exception ex)
            {
                AddLog($"读取全部失败：{ex.Message}");
            }
        }

        private void TryParseBrightness(LightChannelViewModel channel, string response)
        {
            if (string.IsNullOrWhiteSpace(response))
                return;

            response = response.Trim();

            if (response.Length < 5)
                return;

            string valueText = response.Substring(1, 4);

            if (int.TryParse(valueText, out int brightness))
            {
                channel.Brightness = brightness;
                channel.IsLightOn = brightness > 0;
            }
        }

        private void CheckAllLightState()
        {
            IsAllLightOn = Channels.Any(x => x.IsLightOn);
        }

        private void AddLog(string text)
        {
            string time = DateTime.Now.ToString("HH:mm:ss.fff");
            LogText += $"[{time}] {text}{Environment.NewLine}";
        }
    }
}