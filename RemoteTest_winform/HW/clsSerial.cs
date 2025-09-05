using System;
using System.Collections.Generic;
using System.IO.Ports;
using System.Linq;

public class clsSerial : IDisposable
{
    private SerialPort _serialPort;
    private string _portName;
    private int _baudRate;

    public event SerialDataReceivedEventHandler DataReceived
    {
        add { _serialPort.DataReceived += value; }
        remove { _serialPort.DataReceived -= value; }
    }

    public bool IsOpen => _serialPort != null && _serialPort.IsOpen;

    public bool Open(string portName, int baudRate, Parity parity = Parity.None, StopBits stopBits = StopBits.One)
    {
        _portName = portName;
        _baudRate = baudRate;

        if (IsOpen) return true;
        try
        {
            _serialPort = new SerialPort(_portName, _baudRate, parity, 8, stopBits);
            _serialPort.Open();
            _serialPort.DataReceived += Read; // 데이터 수신 이벤트 핸들러 등록
            return true;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error opening port: {ex.Message}");
            return false;
        }
    }

    public bool Close()
    {
        if (!IsOpen) return true;
        try
        {
            _serialPort.DataReceived -= Read;
            _serialPort.Close();

            return true;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error closing port: {ex.Message}");
            return false;
        }
    }

    public bool Write(byte[] data)
    {
        if (!IsOpen) return false;
        try
        {
            _serialPort.Write(data, 0, data.Length);
            return true;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error writing byte array to port: {ex.Message}");
            return false;
        }
    }

    private void Read(object sender, SerialDataReceivedEventArgs e)
    {
        try
        {
            int bytesToRead = _serialPort.BytesToRead;
            byte[] buffer = new byte[bytesToRead];
            _serialPort.Read(buffer, 0, bytesToRead);

            // 바이트 값(HEX)으로 출력
            string hexString = BitConverter.ToString(buffer).Replace("-", " ");
            Console.WriteLine($"[READ HEX] {hexString}");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error reading from port: {ex.Message}");
        }
    }

    public byte[] Read(int timeoutMs = 500)
    {
        _serialPort.ReadTimeout = timeoutMs;
        int waited = 0;
        while (_serialPort.BytesToRead == 0 && waited < timeoutMs)
        {
            System.Threading.Thread.Sleep(10);
            waited += 10;
        }

        int bytesToRead = _serialPort.BytesToRead;
        if (bytesToRead == 0)
            return null; // 타임아웃 동안 데이터가 없으면 null

        byte[] buffer = new byte[bytesToRead];
        try
        {
            _serialPort.Read(buffer, 0, bytesToRead);
            return buffer;
        }
        catch
        {
            return null;
        }
    }

    public void Dispose()
    {
        Close();
        _serialPort?.Dispose();
    }
}

public class PacketParser
{
    private readonly byte[] _startPattern;
    private readonly byte[] _endPattern;

    public PacketParser(byte[] startPattern, byte[] endPattern)
    {
        _startPattern = startPattern;
        _endPattern = endPattern;
    }

    // 패킷 파싱 (버퍼 → 완성된 패킷 리스트 반환)
    public List<byte[]> ExtractPackets(ref List<byte> buffer)
    {
        var packets = new List<byte[]>();

        while (true)
        {
            int start = FindPattern(buffer, _startPattern, 0);
            if (start == -1) break;

            int end = FindPattern(buffer, _endPattern, start + _startPattern.Length);
            if (end == -1) break;

            int packetEnd = end + _endPattern.Length;
            var packet = buffer.Skip(start).Take(packetEnd - start).ToArray();
            packets.Add(packet);

            buffer.RemoveRange(0, packetEnd);
        }
        return packets;
    }

    // 패턴 검색(복수 바이트 대응)
    private int FindPattern(List<byte> data, byte[] pattern, int startIndex)
    {
        for (int i = startIndex; i <= data.Count - pattern.Length; i++)
        {
            bool match = true;
            for (int j = 0; j < pattern.Length; j++)
            {
                if (data[i + j] != pattern[j])
                {
                    match = false;
                    break;
                }
            }
            if (match) return i;
        }
        return -1;
    }
}
