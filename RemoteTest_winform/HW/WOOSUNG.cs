using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;

namespace RemoteTest_winform.HW
{
    internal class WOOSUNG : clsSerial
    {
        PacketParser _parser;
        List<byte> _buffer = new List<byte>();


        byte STX = 0x02; // Start of Text
        byte ADDR_H = 0x30; // Address High Byte
        byte ADDR_L = 0x31; // Address Low Byte
        byte ETX = 0x03; // End of Text

        byte requestDispense = 0x6F;
        byte requsetReset = 0x72;
        byte requestStatus = 0x73;
        byte requestErrorDispenseCount = 0x74;

        byte responseNormal = 0x43;
        byte responseError = 0x45;
        byte responseDispenseEnd = 0x46;
        byte responseDispense = 0x4F;
        byte responseStatus = 0x53;
        byte responseDispenseCount = 0x54;

        int dispenseReadyCount = 0;
        int dispenseErrorCount = 0;
        int dispenseEndCount = 0;
        int dispenseSuccessCount = 0;

        bool error = false;

        public WOOSUNG(string port, int baud)
        {
            Open(port, baud);
            _parser = new PacketParser(new byte[] { 0x02 }, new byte[] { 0x03 });
            DataReceived += WOOSUNG_DataReceived;
        }

        private void WOOSUNG_DataReceived(object sender, System.IO.Ports.SerialDataReceivedEventArgs e)
        {
            byte[] chunk = Read();


            lock (_buffer)
            {
                _buffer.AddRange(chunk);
                var packets = _parser.ExtractPackets(ref _buffer);
                foreach (var packet in packets)
                {
                    HandlePacket(packet); // 고수준 추상 메서드
                }
            }
        }

        private void HandlePacket(byte[] packet)
        {
            // 예: [0x02][0x30][0x31][0x53][status][0x00][0x03]
            if (packet == null || packet.Length < 7)
                return;

            // 패킷 구조 체크
            if (packet[0] != 0x02 || packet[6] != 0x03)
                return;

            // 명령어 체크
            switch (packet[3])
            {
                case 0x43:  // 일반 응답
                    {
                        byte status = packet[4];
                        if (status == 0x06)
                        {
                            Console.WriteLine("ACK");
                            dispenseReadyCount = dispenseEndCount = dispenseSuccessCount = dispenseErrorCount = 0;
                        }
                        else if (status == 0x15)
                            Console.WriteLine("NAK");
                        break;
                    }

                case 0x45:  // 방출 에러
                    {
                        byte count = packet[4];
                        Console.WriteLine("Error Coin Count : " + (int)count);
                        break;
                    }

                case 0x46:  // 방출 완료
                    {
                        byte count = packet[4];
                        Console.WriteLine("End Coin Count : " + (int)count);
                        break;
                    }

                case 0x4F:  // 방출 준비
                    {
                        byte count = packet[4];
                        Console.WriteLine("Ready Coin Count : " + (int)count);
                        break;
                    }

                case 0x53:  // 장치 상태
                    {
                        byte status = packet[4];
                        string[] bitDescriptions = new string[]
                        {
                        "Hopper Initialize",
                        "Coin Shortage",
                        "Motor Error",
                        "Serial Protocol Error",
                        "Coin Dispensing",
                        "Coin Dispense End",
                        "Coin Dispense Error",
                        "Hopper Enable"
                        };

                        for (int i = 0; i < 8; i++)
                        {
                            bool isOn = ((status >> i) & 0x01) != 0;
                            Console.WriteLine($"{bitDescriptions[i],-24}: {(((status >> i) & 1) != 0 ? "ON" : "OFF")}");
                        }

                        error = ((status & 0x4F) != 0) || ((status & 0x80) == 0);
                        
                        string x = error ? "ON" : "OFF";
                        Console.WriteLine($"에러상태 : {x}");
                        break;
                    }

                case 0x54:  // 방출 완료
                    {
                        byte count = packet[4];
                        Console.WriteLine("Success Coin Count : " + (int)count);
                        break;
                    }

                default:
                    Console.WriteLine($"알 수 없는 패킷: {BitConverter.ToString(packet)}");
                    break;
            }
        }

        private byte[] ReadPacket()
        {
            List<byte> buffer = new List<byte>();
            Stopwatch sw = new Stopwatch();
            sw.Start();

            const int TIMEOUT_MS = 1000;  // 1초 타임아웃 예시

            while (true)
            {
                // 예시: 동기식 Read
                {
                    byte[] chunk = Read();
                    buffer.AddRange(chunk);

                    int start = buffer.IndexOf(0x02); // STX
                    int end = buffer.IndexOf(0x03, start + 1); // ETX
                    if (start != -1 && end != -1 && end > start)
                    {
                        byte[] packet = buffer.Skip(start).Take(end - start + 1).ToArray();

                        buffer.RemoveRange(0, end + 1);

                        // 패킷 처리 후 타이머 리셋
                        sw.Stop();

                        return packet;
                    }
                }

                // 타임아웃 체크
                if (sw.ElapsedMilliseconds > TIMEOUT_MS)
                {
                    if (buffer.Count > 0)
                    {
                        buffer.Clear(); // or 에러 처리
                    }
                    sw.Stop();
                }

                Thread.Sleep(10); // busy loop 방지
            }
        }

        /// <summary>
        /// 추가 수정 필요(리턴, 바이트 값 처리) 테스트 코드 상태
        /// Hopper 장치의 상태를 요청하여 출력합니다.
        /// 정상적으로 응답을 받지 못하면 -1를 반환합니다.
        /// </summary>
        /// <returns> 성공시 상태코드, 실패시 -1</returns>
        public int GetStatus()
        {
            byte cmd = requestStatus; // request status byte

            Write(new byte[] { STX, ADDR_H, ADDR_L, cmd, ETX });

            return 0;
            var response = ReadPacket();
            Console.WriteLine(BitConverter.ToString(response));

            if (response.Length >= 7)
            {
                if (response[0] != STX || response[1] != ADDR_H || response[2] != ADDR_L || response[6] != ETX)
                {
                    Console.WriteLine("No");
                    return -1;
                }

                if (response[3] == responseStatus)
                {
                    byte status = response[4];
                    string[] messages = {
                                            "Init",
                                            "Coin Shortage",
                                            "Motor Error",
                                            "Command Error",
                                            "Coin Discharging",
                                            "Coin Discharging End",
                                            "Coin Discharging Error",
                                            "Enable"
                                        };

                    for (int i = 0; i < 8; i++)
                        Console.WriteLine($"{messages[i],-24}: {(((status >> i) & 1) != 0 ? "ON" : "OFF")}");

                    return status;
                }
            }

            return -1; // 응답이 유효하지 않거나 상태 코드가 없음
        }

        public int RequestReset()
        {
            dispenseReadyCount = dispenseEndCount = dispenseSuccessCount = dispenseErrorCount = 0;
            byte cmd = requsetReset; // reset command byte
            Write(new byte[] { STX, ADDR_H, ADDR_L, cmd, ETX });

            return 0;
            var response = ReadPacket();
            Console.WriteLine(BitConverter.ToString(response));

            if (response.Length >= 7)
            {
                if (response[0] != STX || response[1] != ADDR_H || response[2] != ADDR_L || response[6] != ETX)
                {
                    Console.WriteLine("No");
                    return -1;
                }
                if (response[3] == responseNormal && response[4] == 0x06)
                {
                    Console.WriteLine("Reset successful");
                    return 0; // 성공
                }
            }

            return -1; // 응답이 유효하지 않거나 리셋 실패
        }

        public int RequsetDispense(int DispenseCount)
        {
            byte cmd = requestDispense; // dispense command byte
            byte bcc = (byte)(ADDR_H ^ ADDR_L ^ cmd ^ (byte)DispenseCount);
            Write(new byte[] { STX, ADDR_H, ADDR_L, cmd, (byte)DispenseCount, bcc, ETX });

            return 0;

            var response = ReadPacket();
            Console.WriteLine($"응답 = {BitConverter.ToString(response)}");

            if (response.Length >= 7)
            {
                if (response[0] != STX || response[1] != ADDR_H || response[2] != ADDR_L || response[6] != ETX)
                {
                    Console.WriteLine("No");
                    return -1;
                }
                if (response[3] == responseDispense)
                {
                    Console.WriteLine("Dispense successful");
                    return 0; // 성공
                }
            }
            return -1; // 응답이 유효하지 않거나 디스펜스 실패
        }

        public int RequestHopperErrorDispenseCount()
        {
            byte cmd = requestErrorDispenseCount; // reset command byte
            Write(new byte[] { STX, ADDR_H, ADDR_L, cmd, ETX });

            return 0;
            var response = ReadPacket();
            Console.WriteLine($"응답 = {BitConverter.ToString(response)}");

            if (response.Length >= 7)
            {
                if (response[0] != STX || response[1] != ADDR_H || response[2] != ADDR_L || response[6] != ETX)
                {
                    Console.WriteLine("No");
                    return -1;
                }
                if (response[3] == responseNormal)
                {
                    Console.WriteLine("정상");
                    return 0; // 성공
                }
                else if (response[3] == responseError)
                {
                    Console.WriteLine($"에러 배출수량:{(int)response[4]}");
                }
            }

            return -1; // 응답이 유효하지 않거나 명령 실패
        }
    }
}


// Woosung : Hopper : Serial 구조로 변경
// Hopper 특성 파악 (필요한 공통 메서드)
