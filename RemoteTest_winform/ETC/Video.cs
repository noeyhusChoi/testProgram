using OpenCvSharp;
using ReaLTaiizor.Controls;
using System;
using System.Drawing;
using System.Windows.Forms;

namespace DoubleBuffredVideoRender
{
    public class Video : IDisposable
    {
        // 더블버퍼 관련 필드 삭제

        private readonly VideoCapture _videoCapture;
        private readonly Mat _frame;
        public Rectangle _rect;
        private readonly Control _control;
        private readonly Form _form;
        private readonly Timer _timer;
        private const double intervalCorrectionRatio = 0.85;
        public Bitmap _frame_;


        public bool IsRun { get; private set; } = false;
        public bool IsLoop { get; set; } = true;

        public Video(string videoPath, Rectangle rect, Control targetControl)
        {
            _videoCapture = new VideoCapture(videoPath);
            _frame = new Mat();
            _control = targetControl;
            _rect = rect;

            _timer = new Timer();
            _timer.Interval = (int)Math.Round((1000.0 / _videoCapture.Fps) * intervalCorrectionRatio);
            _timer.Tick += Timer_Tick;
        }

        public Video(string videoPath, Rectangle rect, Form form)
        {
            _videoCapture = new VideoCapture(videoPath);
            _frame = new Mat();
            _form = form;
            _rect = rect;

            _timer = new Timer();
            _timer.Interval = (int)Math.Round((1000.0 / _videoCapture.Fps) * intervalCorrectionRatio);
            _timer.Tick += Timer_Tick;
        }

        private void Timer_Tick(object sender, EventArgs e)
        {
            try
            {
                RenderNextFrame();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"TIMER TICK ERROR : {ex.Message}");
                Stop();
            }
        }

        public void Start()
        {
            if (!IsRun)
            {
                _timer.Start();
                IsRun = true;
            }
        }

        public void Stop()
        {
            if (IsRun)
            {
                _timer.Stop();
                IsRun = false;
            }
        }

        // 더블버퍼 관련 AllocateBuffer 제거

        public void RenderNextFrame()
        {
            if (_videoCapture.Read(_frame) && !_frame.Empty())
            {
                using (var tmpFrame = new Mat())
                {
                    try
                    {
                        Cv2.Resize(_frame, tmpFrame, new OpenCvSharp.Size(_rect.Width, _rect.Height), interpolation: InterpolationFlags.Cubic);
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"FRAME RESIZE ERROR : {ex.Message}");
                        Stop();
                        return;
                    }
                    if (_frame_ != null)
                    {
                        _frame_.Dispose();
                        _frame_ = null;
                    }
                    _frame_ = OpenCvSharp.Extensions.BitmapConverter.ToBitmap(tmpFrame);
                    _form?.Invalidate();
                }
            }
            else
            {
                if (IsLoop)
                {
                    _videoCapture.Set(VideoCaptureProperties.PosFrames, 0);
                    return;
                }
                else
                {
                    Stop();
                    return;
                }
            }
        }

        public void Dispose()
        {
            Stop();
            _frame?.Dispose();
            _videoCapture?.Dispose();
            // 더블버퍼 Dispose 삭제
        }
    }
}
