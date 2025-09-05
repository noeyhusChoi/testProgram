using System;
using System.Collections.Generic;
using System.Drawing.Imaging;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Timers;
using System.Windows.Forms;
using log4net.Core;

namespace MoneyBoxLib
{
    public class GifImage : IDisposable
    {
        private Image gifImage;

        private readonly FrameDimension _dim;

        private Rectangle rect;

        private readonly int frameCount;

        private int frameIndex;

        private Bitmap currentFrameBmp;

        private Size currentFrameSize;

        private System.Timers.Timer redraw;

        private readonly Form frm;

        private readonly Control control;

        public bool IsRun;

        public Size FrameSize => currentFrameSize;

        public Bitmap CurrentFrame => currentFrameBmp;

        private List<int> frameDurations = new List<int>();
        private bool IsFixedInterval = true;

        public Rectangle Rect
        {
            get
            {
                return rect;
            }
            set
            {
                rect = value;
            }
        }

        public GifImage(string path, Rectangle _rect, Form form)
        {
            frm = form;
            rect = _rect;
            frameIndex = 0;
            gifImage = Image.FromFile(path);
            currentFrameBmp = (Bitmap)gifImage;
            _dim = new FrameDimension(gifImage.FrameDimensionsList[0]);
            frameCount = gifImage.GetFrameCount(_dim);
            currentFrameSize = new Size(currentFrameBmp.Width, currentFrameBmp.Height);
        }

        public GifImage(string path, Rectangle _rect, Control ctrl)
        {
            control = ctrl;
            rect = _rect;
            frameIndex = 0;
            gifImage = Image.FromFile(path);
            currentFrameBmp = (Bitmap)gifImage;
            _dim = new FrameDimension(gifImage.FrameDimensionsList[0]);
            frameCount = gifImage.GetFrameCount(_dim);
            currentFrameSize = new Size(currentFrameBmp.Width, currentFrameBmp.Height);
        }

        ~GifImage()
        {
        }

        public void Dispose()
        {
            Stop();

            lock (gifImage)
            {
                if (gifImage != null)
                {
                    gifImage.Dispose();
                    gifImage = null;
                }

                if (currentFrameBmp != null)
                {
                    currentFrameBmp.Dispose();
                    currentFrameBmp = null;
                }
            }                
        }

        public void Start(int fps = 0)
        {
            if (!IsRun)
            {
                if (fps == 0)
                    IsFixedInterval = false;

                if (IsFixedInterval != true)
                {
                    frameDurations.Clear();

                    PropertyItem item = gifImage.GetPropertyItem(0x5100);

                    // 프레임 수 만큼 duration 추출 (1/100초 단위 → ms 변환)
                    byte[] values = item.Value;
                    for (int i = 0; i < frameCount; i++)
                    {
                        // 4바이트마다 하나의 정수 (int32)
                        int delay = BitConverter.ToInt32(values, i * 4) * 10;
                        if (delay <= 0)
                            delay = 100;

                        frameDurations.Add(delay);
                    }

                    if (frameDurations != null && frameDurations.Count > 0)
                        fps = frameDurations[0];
                }
                
                frameIndex = 0;

                redraw = new System.Timers.Timer
                {
                    Enabled = true,
                    Interval = fps
                };

                redraw.Elapsed += Proc;
                IsRun = true;
                redraw.Start();
            }
        }

        public void Stop()
        {
            if (redraw != null && IsRun)
            {
                IsRun = false;
                redraw.Stop();
                redraw.Dispose();
                redraw = null;
            }
        }

        public void NextFrame()
        {
            try
            {
                if (gifImage == null)
                    return;

                lock (gifImage)
                {
                    gifImage.SelectActiveFrame(_dim, frameIndex);

                    currentFrameBmp = (Bitmap)gifImage;
                    currentFrameSize = new Size(currentFrameBmp.Size.Width, currentFrameBmp.Size.Height);
                    frm?.Invalidate(Rect);
                    control?.Invalidate(Rect);

                    if (IsFixedInterval != true)
                    {
                        // 다음 프레임 타이머 조정
                        if (frameDurations != null && frameIndex < frameDurations.Count)
                        {
                            int nextDelay = frameDurations[frameIndex];
                            if (nextDelay <= 0)
                                nextDelay = 100;

                            if (redraw != null)
                                redraw.Interval = nextDelay;
                        }
                    }

                    frameIndex++;
                    if (frameIndex >= frameCount)
                    {
                        frameIndex = 0;
                    }
                }
            }
            catch
            {
            }
        }

        private void Proc(object sender, ElapsedEventArgs e)
        {
            NextFrame();
        }
    }
}
