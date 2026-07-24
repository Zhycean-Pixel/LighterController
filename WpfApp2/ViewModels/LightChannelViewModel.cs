using System;
using System.IO.Ports;
using System.Text;
using System.Threading;

namespace WpfApp2.Services
{
    public class LightControllerService
    {
        private SerialPort? _serialPort;
        private readonly object _lockObj = new object();

        public bool IsOpen => _serialPort != null && _serialPort.IsOpen;

        public void Open(string portName)
        {
            if (IsOpen)
                return;

            _serialPort = new SerialPort
            {
                PortName = portName,
                BaudRate = 19200,
                DataBits = 8,
                StopBits = StopBits.One,
                Parity = Parity.None,
                Encoding = Encoding.ASCII,
                ReadTimeout = 500,
                WriteTimeout = 500
            };

            _serialPort.Open();
        }

        public void Close()
        {
            if (_serialPort == null)
                return;

            if (_serialPort.IsOpen)
                _serialPort.Close();

            _serialPort.Dispose();
            _serialPort = null;
        }

        public string SendCommand(string command)
        {
            lock (_lockObj)
            {
                if (!IsOpen || _serialPort == null)
                    throw new InvalidOperationException("串口未打开");

                _serialPort.DiscardInBuffer();
                _serialPort.DiscardOutBuffer();

                _serialPort.Write(command);

                Thread.Sleep(100);

                string response = _serialPort.ReadExisting();

                return response.Trim();
            }
        }

        public string BuildWriteCommand(char channelCode, int brightness)
        {
            if (brightness < 0)
                brightness = 0;

            if (brightness > 255)
                brightness = 255;

            return $"S{channelCode}{brightness:0000}#";
        }

        public string BuildReadCommand(char channelCode)
        {
            return $"S{channelCode}#";
        }
    }
}