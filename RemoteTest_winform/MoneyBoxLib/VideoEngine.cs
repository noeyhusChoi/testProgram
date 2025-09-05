using OpenCvSharp;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace MoneyBoxLib
{
    public class VideoRenderer : IDisposable
    {
        // 그래픽 객체와 이중 버퍼링을 위한 필드
        private BufferedGraphics _bufferedGraphics;                           // 이중 버퍼(깜빡임 방지)
        private readonly BufferedGraphicsContext _bufferedGraphicsContext;    // BufferedGraphics 관리 객체

        // 비디오 캡처 객체와 현재 프레임을 저장할 필드
        private readonly VideoCapture _videoCapture;                          // OpenCVSharp 비디오 캡처 객체
        private readonly Mat _frame;                                          // 현재 프레임 이미지

        // 렌더링 크기와 대상 컨트롤
        private readonly Rectangle _rect;                                     // 렌더링 영역
        private readonly Control _control;                                    // 렌더링 대상 WinForms 컨트롤

        // 타이머를 사용하여 프레임을 주기적으로 렌더링
        private readonly Timer _timer;
        private const double intervalCorrectionRatio = 0.85;                // 랜더링 처리 시간 및 타이머 정밀도 보정

        public bool IsRun { get; private set; } = false;             // 재생 여부
        public bool IsLoop { get; set; } = true;                     // 루프 재생 여부

        /// <summary>
        /// 생성자. 비디오 파일 경로, 출력 컨트롤, 출력 크기 전달
        /// </summary>
        public VideoRenderer(string videoPath, Rectangle rect, Control targetControl)
        {
            _bufferedGraphicsContext = BufferedGraphicsManager.Current;
            _videoCapture = new VideoCapture(videoPath);
            _frame = new Mat();
            _control = targetControl;
            _rect = rect;

            AllocateBuffer();    // 이중 버퍼 할당

            _timer = new Timer();
            _timer.Interval = (int)Math.Round((1000.0 / _videoCapture.Fps) * intervalCorrectionRatio);
            _timer.Tick += Timer_Tick;
        }

        /// <summary>
        /// 타이머 틱 이벤트. 실제 영상 재생 시간과 프레임을 동기화
        /// </summary>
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

        /// <summary>
        /// 비디오 재생 시작
        /// </summary>
        public void Start()
        {
            if (!IsRun)
            {
                _timer.Start();
                IsRun = true;
            }
        }

        /// <summary>
        /// 비디오 재생 일시정지
        /// </summary>
        public void Stop()
        {
            if (IsRun)
            {
                _timer.Stop();
                IsRun = false;
            }
        }

        /// <summary>
        /// 이중 버퍼(BufferedGraphics) 새로 할당 (윈도우 크기 바뀔 때 등)
        /// </summary>
        private void AllocateBuffer()
        {
            _bufferedGraphics?.Dispose();
            _bufferedGraphics = _bufferedGraphicsContext.Allocate(
                _control.CreateGraphics(),
                _rect
            );
        }

        /// <summary>
        /// 다음 프레임을 읽어서 실제 영상 시간에 맞춰 렌더링
        /// </summary>
        public void RenderNextFrame()
        {
            // 실제 프레임 읽기 및 그리기
            if (_videoCapture.Read(_frame) && !_frame.Empty())
            {
                using (var tmpFrame = new Mat())
                {
                    try
                    {
                        // 프레임을 지정 크기로 리사이즈 (interpolation : 이미지 처리 알고리즘)
                        Cv2.Resize(_frame, tmpFrame, new OpenCvSharp.Size(_rect.Width, _rect.Height), interpolation: InterpolationFlags.Cubic);
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"FRAME RESIZE ERROR : {ex.Message}");
                        Stop();
                        return;
                    }

                    using (var bitmap = OpenCvSharp.Extensions.BitmapConverter.ToBitmap(tmpFrame))
                    {
                        Graphics g = _bufferedGraphics.Graphics;
                        g.Clear(Color.Black); // 이전 내용 지움
                        g.DrawImage(bitmap, _rect);

                        try
                        {
                            using (Graphics gWin = _control.CreateGraphics())
                            {
                                _bufferedGraphics.Render(gWin);
                            }
                        }
                        catch (Exception ex)
                        {
                            Console.WriteLine($"GRAPHICS RENDER ERROR : {ex.Message}");
                            Stop();
                            return;
                        }
                    }
                }
            }
            else
            {
                // 영상 끝: 루프 또는 정지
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

        /// <summary>
        /// 자원 해제 (명시적으로 호출 혹은 using 구문 지원)
        /// </summary>
        public void Dispose()
        {
            Stop();
            _bufferedGraphics?.Dispose();
            _frame?.Dispose();
            _videoCapture?.Dispose();
        }
    }
}
