using DoubleBuffredVideoRender;
using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace RemoteTest_winform
{
    public partial class Frm : Form
    {
        Video Video;
        Image myImage = Image.FromFile(@"C:\Users\niaci\Downloads\Group 1410125814.png");
        public Frm()
        {
            this.DoubleBuffered = true; // 폼 자체의 더블 버퍼링 활성화
            InitializeComponent();


            string videoPath = Path.Combine(
           AppDomain.CurrentDomain.BaseDirectory,
           @"Resources\test4 9：16  With Text 2025-06-26-17-39-23.mp4");

            Video = new Video(videoPath , new Rectangle(0, 0, 1920, 980), this);
            Video.Start();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            
            if (Video != null)
            {
                if (Video.IsRun && Video._frame_ != null)
                {
                    lock (Video._frame_)
                    {
                        g.DrawImage(Video._frame_, Video._rect);
                    }
                }
            }

            base.OnPaint(e);


            // (0,0)에 원본 크기로 그림
            g.DrawImage(myImage, new Rectangle(136, 630, 1680, 285));
        }
    }
}
