using DoubleBuffredVideoRender;
using System;
using System.Drawing;
using System.IO;
using System.IO.Ports;
using System.Threading;
using System.Windows.Forms;

namespace RemoteTest_winform
{
    public partial class Form1 : Form
    {
        private Image myImage;
        private Video _video;

        public Form1()
        {
            myImage = Image.FromFile(@"C:\Users\niaci\Downloads\Group 1410125814.png");

            this.DoubleBuffered = true;
            InitializeComponent();

            // 영상 재생 테스트
            string videoPath = @"C:\Users\niaci\Downloads\0618.mp4";  // 비디오 파일 경로
            videoPath = Path.Combine(System.AppDomain.CurrentDomain.BaseDirectory, @"Resources\test4 9：16  With Text 2025-06-26-17-39-23.mp4");


            _video = new Video(videoPath, new Rectangle(0, 0, 1920, 980), this);
            _video.Start();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);

            Graphics g = e.Graphics;

            if (_video != null)
            {
                if (_video.IsRun && _video._frame_ != null)
                {
                    lock (_video._frame_)
                    {
                        g.DrawImage(_video._frame_, _video._rect);
                    }
                }
            }

            g.DrawImage(myImage, new Rectangle(136, 630, 1680, 285));
        }


        private void button1_Click(object sender, EventArgs e)
        {
            //MoneyBoxLib.SoundControl.SoundCtrl["Coin"].Play();


            //string portName = "COM4"; // 환경에 맞게 수정
            //SerialPort port = new SerialPort(portName, 9600, Parity.Even, 8, StopBits.One);

            //try
            //{
            //    port.Open();
            //    Console.WriteLine("포트 오픈됨");

            //    port.DiscardInBuffer();

            //    // 1. 리셋 명령 전송: 0x70 0x12 0x73
            //    byte[] resetCmd = new byte[] { 0x70, 0x12, 0x73 };
            //    port.Write(resetCmd, 0, resetCmd.Length);
            //    Console.WriteLine("리셋 명령 전송: 70 12 73");

            //    // 2. 응답 대기 및 읽기
            //    Thread.Sleep(300); // 응답 대기시간 (상황에 맞게 늘리거나 줄일 수 있음)

            //    int bytesToRead = port.BytesToRead;
            //    byte[] response = new byte[bytesToRead];
            //    int read = port.Read(response, 0, bytesToRead);

            //    // 3. 응답 Hex로 출력
            //    Console.WriteLine("응답 (HEX): " + BitConverter.ToString(response));

            //    // 4. 시작 코드(0x3A) 확인
            //    if (response.Length > 0 && response[0] == 0x3A)
            //        Console.WriteLine("정상적으로 리셋되어 Hopper 정보가 재출력되었습니다.");
            //    else
            //        Console.WriteLine("예상과 다른 응답 또는 미수신");

            //    port.Close();
            //}
            //catch (Exception ex)
            //{
            //    Console.WriteLine("에러: " + ex.Message);
            //}
        }
    }
}
