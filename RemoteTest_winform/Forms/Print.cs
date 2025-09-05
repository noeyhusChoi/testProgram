//#define USE_DLL

using Hwasung_API;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.IO.Ports;
using System.Text;
using System.Windows.Forms;


namespace RemoteTest_winform
{
    public enum DitherMode { None, OrderedBayer8, FloydSteinberg }

    public static class EscPosRasterGsV0 // .NET Framework 4.7
    {
        /// <summary>
        /// JPG/PNG -> GS v 0 라스터 명령 청크 생성 (감마/명암/디더링 포함)
        /// </summary>
        /// <param name="imageBytes">원본 이미지</param>
        /// <param name="maxWidthDots">프린터 가로 최대 도트(예: 512/576/640)</param>
        /// <param name="m">확대 모드(0=1배,1=가로2배,2=세로2배,3=둘다2배)</param>
        /// <param name="gamma">감마(기본 1.6 권장)</param>
        /// <param name="brightness">밝기 보정(-100~+100, 기본 0)</param>
        /// <param name="contrast">대비 보정(-100~+100, 기본 10~20 권장)</param>
        /// <param name="dither">디더링 모드</param>
        public static List<byte[]> ToGsV0Chunks(
            byte[] imageBytes,
            int maxWidthDots = 512,
            byte m = 0,
            double gamma = 1.6,
            int brightness = 0,
            int contrast = 15,
            DitherMode dither = DitherMode.FloydSteinberg)
        {
            const int MaxXBytes = 150;  // 가로 바이트 한도
            const int MaxYLines = 436;  // 세로 라인 한도

            using (var ms = new MemoryStream(imageBytes))
            using (var src = Image.FromStream(ms))
            {
                // 1) 비율 유지 리사이즈 (가로 제한)
                int targetW = Math.Min(maxWidthDots, src.Width);
                int targetH = (int)Math.Round(src.Height * (targetW / (double)src.Width));
                using (var bmp = new Bitmap(targetW, targetH, PixelFormat.Format24bppRgb))
                using (var g = Graphics.FromImage(bmp))
                {
                    g.Clear(Color.White);
                    g.DrawImage(src, new Rectangle(0, 0, targetW, targetH));

                    // 2) 그레이스케일 + 감마/밝기/대비 LUT 반영 (LockBits로 고속)
                    byte[] gray = ToGrayscaleWithLut(bmp, gamma, brightness, contrast);

                    // 3) 디더링 → 1bpp 모노(boolean) 생성
                    bool[,] mono;
                    switch (dither)
                    {
                        case DitherMode.OrderedBayer8:
                            mono = OrderedBayer8(gray, targetW, targetH);
                            break;
                        case DitherMode.FloydSteinberg:
                            mono = FloydSteinberg(gray, targetW, targetH);
                            break;
                        default:
                            mono = Threshold(gray, targetW, targetH, 127);
                            break;
                    }

                    // 4) 가로 바이트 한도 초과 시 축소
                    int xBytes = (targetW + 7) / 8;
                    if (xBytes > MaxXBytes)
                    {
                        int maxDots = MaxXBytes * 8;
                        double scale = maxDots / (double)targetW;
                        int newW = maxDots;
                        int newH = Math.Max(1, (int)Math.Round(targetH * scale));
                        mono = ResampleBinary(mono, targetW, targetH, newW, newH);
                        targetW = newW; targetH = newH;
                        xBytes = (targetW + 7) / 8;
                    }

                    // 5) 세로 436라인씩 분할하여 GS v 0 청크 생성
                    var chunks = new List<byte[]>();
                    for (int y0 = 0; y0 < targetH; y0 += MaxYLines)
                    {
                        int lines = Math.Min(MaxYLines, targetH - y0);
                        byte xL = (byte)(xBytes & 0xFF);
                        byte xH = (byte)((xBytes >> 8) & 0xFF);
                        byte yL = (byte)(lines & 0xFF);
                        byte yH = (byte)((lines >> 8) & 0xFF);

                        using (var outMs = new MemoryStream())
                        {
                            // 헤더: GS v 0 m xL xH yL yH
                            outMs.WriteByte(0x1D);
                            outMs.WriteByte(0x76);
                            outMs.WriteByte(0x30);
                            outMs.WriteByte(m);
                            outMs.WriteByte(xL);
                            outMs.WriteByte(xH);
                            outMs.WriteByte(yL);
                            outMs.WriteByte(yH);

                            // 데이터: (xBytes * lines) 바이트
                            for (int yy = 0; yy < lines; yy++)
                            {
                                int row = y0 + yy;
                                for (int xb8 = 0; xb8 < xBytes; xb8++)
                                {
                                    byte b = 0;
                                    for (int bit = 0; bit < 8; bit++)
                                    {
                                        int x = xb8 * 8 + bit;
                                        bool black = (x < targetW) && mono[row, x];
                                        if (black) b |= (byte)(0x80 >> bit);
                                    }
                                    outMs.WriteByte(b);
                                }
                            }

                            chunks.Add(outMs.ToArray());
                        }
                    }

                    return chunks;
                }
            }
        }

        // ---- 내부 도우미들 -------------------------------------------------

        // 24bpp -> grayscale(byte[]) with Gamma/Brightness/Contrast LUT
        private static byte[] ToGrayscaleWithLut(Bitmap bmp, double gamma, int brightness, int contrast)
        {
            int w = bmp.Width, h = bmp.Height;
            byte[] data = new byte[w * h];

            // LUT 준비
            byte[] lut = BuildLut(gamma, brightness, contrast);

            var rect = new Rectangle(0, 0, w, h);
            var bd = bmp.LockBits(rect, ImageLockMode.ReadOnly, PixelFormat.Format24bppRgb);
            try
            {
                int stride = bd.Stride;
                unsafe
                {
                    byte* p = (byte*)bd.Scan0;
                    for (int y = 0; y < h; y++)
                    {
                        byte* row = p + y * stride;
                        int off = y * w;
                        for (int x = 0; x < w; x++)
                        {
                            byte b = row[x * 3 + 0];
                            byte g = row[x * 3 + 1];
                            byte r = row[x * 3 + 2];
                            // 표준 가중치
                            int gray = (int)(0.299 * r + 0.587 * g + 0.114 * b);
                            data[off + x] = lut[gray < 0 ? 0 : (gray > 255 ? 255 : gray)];
                        }
                    }
                }
            }
            finally
            {
                bmp.UnlockBits(bd);
            }
            return data;
        }

        // 감마/밝기/대비 적용 LUT (0..255 -> 0..255)
        private static byte[] BuildLut(double gamma, int brightness, int contrast)
        {
            // brightness: -100..+100 -> -255..+255 근사
            double b = brightness * 255.0 / 100.0;
            // contrast: -100..+100 -> 0..~ 두배 근사
            double c = Math.Pow((100.0 + contrast) / 100.0, 2);

            var lut = new byte[256];
            double invGamma = 1.0 / Math.Max(0.1, gamma);

            for (int i = 0; i < 256; i++)
            {
                // 감마
                double g = Math.Pow(i / 255.0, invGamma) * 255.0;
                // 대비(중심 128 기준)
                double v = ((g - 128.0) * c) + 128.0;
                // 밝기
                v += b;
                if (v < 0) v = 0; else if (v > 255) v = 255;
                lut[i] = (byte)v;
            }
            return lut;
        }

        // 단순 임계값
        private static bool[,] Threshold(byte[] gray, int w, int h, byte th)
        {
            var mono = new bool[h, w];
            int idx = 0;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++, idx++)
                    mono[y, x] = gray[idx] <= th;
            return mono;
        }

        // Ordered Bayer 8x8
        private static bool[,] OrderedBayer8(byte[] gray, int w, int h)
        {
            int[,] bayer = new int[,]{
            {0,48,12,60,3,51,15,63},
            {32,16,44,28,35,19,47,31},
            {8,56,4,52,11,59,7,55},
            {40,24,36,20,43,27,39,23},
            {2,50,14,62,1,49,13,61},
            {34,18,46,30,33,17,45,29},
            {10,58,6,54,9,57,5,53},
            {42,26,38,22,41,25,37,21}
        };
            var mono = new bool[h, w];
            int idx = 0;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++, idx++)
                {
                    int t = bayer[y & 7, x & 7] * 4; // 0..63 -> 0..252
                    mono[y, x] = gray[idx] <= t;
                }
            return mono;
        }

        // Floyd–Steinberg Error Diffusion
        private static bool[,] FloydSteinberg(byte[] gray, int w, int h)
        {
            // double 버퍼로 에러 누적
            var buf = new double[w * h];
            for (int i = 0; i < buf.Length; i++) buf[i] = gray[i];

            var mono = new bool[h, w];
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    int i = y * w + x;
                    double old = buf[i];
                    double newVal = old < 128 ? 0 : 255;
                    mono[y, x] = (newVal == 0); // 0=검정
                    double err = old - newVal;

                    // 분배(우:7/16, 좌하:3/16, 하:5/16, 우하:1/16)
                    if (x + 1 < w) buf[i + 1] += err * 7 / 16.0;
                    if (y + 1 < h)
                    {
                        if (x > 0) buf[i + w - 1] += err * 3 / 16.0;
                        buf[i + w] += err * 5 / 16.0;
                        if (x + 1 < w) buf[i + w + 1] += err * 1 / 16.0;
                    }
                }
            }
            return mono;
        }

        // 최근접 리샘플(바이너리)
        private static bool[,] ResampleBinary(bool[,] src, int sw, int sh, int dw, int dh)
        {
            var dst = new bool[dh, dw];
            for (int y = 0; y < dh; y++)
            {
                int sy = Math.Min(sh - 1, (int)Math.Round(y * (sh / (double)dh)));
                for (int x = 0; x < dw; x++)
                {
                    int sx = Math.Min(sw - 1, (int)Math.Round(x * (sw / (double)dw)));
                    dst[y, x] = src[sy, sx];
                }
            }
            return dst;
        }
    }
    public partial class Print : Form
    {
        HWASUNG _hw;
        //private clsSerial _serial;
        private bool m_bIsOpened = false;
        private byte status = 0x00; // 프린터 상태 변수

        public Print()
        {
            InitializeComponent();
            //label1.DataBindings.Add("Text", status, "status", true, DataSourceUpdateMode.OnPropertyChanged);

            _hw = new HWASUNG();
            _hw.Open("COM10", 19200);
        }


        #region 텍스트 포맷팅 함수
        string MakePadLeftString2(string szText1, string szText2)
        {
            int nText1 = Encoding.Default.GetByteCount(szText1);
            int nText2 = Encoding.Default.GetByteCount(szText2);
            int nSpace = 46 - (nText1 + nText2);

            string szSpace = new string(' ', nSpace);

            return string.Format("{0}{1}{2}\r\n", szText1, szSpace, szText2);
        }

        string MakePadLeftString3(string szText)
        {
            int nText = Encoding.Default.GetByteCount(szText);
            int nSpace = 46 - nText;

            string szSpace = new string(' ', nSpace);

            return string.Format("{0}{1}\r\n", szSpace, szText);
        }
        #endregion

        #region 프린트 테스트 코드
        private Dictionary<string, Tuple<string, string>> dict = new Dictionary<string, Tuple<string, string>>()
        {
            { "Title", new Tuple<string, string>("환전영수증", "CURRENCY EXCHANGE RECEIPT") },
            { "Company", new Tuple<string, string>("주식회사 머니박스", "MONEYBOX") },
            { "Telephone", new Tuple<string, string>("TEL:02-0000-0000", "TEL:02-0000-0000") },
            { "Address", new Tuple<string, string>("주소:서울특별시 용산구 한강대로 393", "ADDRESS:393, HANGANG-daero, Yongsan-gu, Seoul") },
            { "Date", new Tuple<string, string>("거래일시", "DATE") },
            { "Num", new Tuple<string, string>("거래번호", "TRANSACTION") },
            { "Currency", new Tuple<string, string>("통화", "CURRENCY") },
            { "ExchangeRate", new Tuple<string, string>("환율", "EXCHANGE RATE") },
            { "AmountPaid", new Tuple<string, string>("지불금액", "AMOUNT PAID") },
            { "AmountExchange", new Tuple<string, string>("환전금액", "AMOUNT EXCHANGE") }
        };

        string GetLocalizedValue(string key, bool isKorean = false)
          => dict.TryGetValue(key, out var t) ? (isKorean ? t.Item1 : t.Item2) : key;

        private void TEST_Click(object sender, EventArgs e)
        {
            string line = "\r\n";
            string dash = new string('=', 46) + line;

            string title = string.Empty;
            title += GetLocalizedValue("Title") + line;
            title += line + line;

            _hw.setAlign(1);            // 가운데 정렬
            _hw.textStyle(0, 1, 0, 1);   // 크기: 2배, 밑줄 없음, 볼드 없음
            _hw.printStr(title);        // 출력

            string info = string.Empty;
            info += GetLocalizedValue("Company") + line;
            info += GetLocalizedValue("Telephone") + line;
            info += GetLocalizedValue("Address") + line;
            info += line + line;

            _hw.setAlign(0);            // 왼쪽 정렬
            _hw.textStyle(0, 0, 0, 0);   // 초기화
            _hw.printStr(info);         // 출력

            string info2 = string.Empty;
            info2 += MakePadLeftString2(GetLocalizedValue("Date"), DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            info2 += MakePadLeftString2(GetLocalizedValue("Num"), "0000");

            _hw.printStr(info2);
            _hw.printStr(dash);

            string current = string.Empty;
            current += MakePadLeftString2(GetLocalizedValue("Currency"), "JPY");
            current += MakePadLeftString2(GetLocalizedValue("ExchangeRate"), "9.239100");
            current += MakePadLeftString2(GetLocalizedValue("AmountPaid"), "10,000 JPY");
            current += MakePadLeftString2(GetLocalizedValue("AmountExchange"), "92,300 KRW");

            _hw.printStr(current);
            _hw.printStr(dash);
            _hw.printStr(line);
            _hw.printStr(line);

            _hw.cut();

        }
        #endregion

        #region 프린트 이미지 코드
        public void PrintImage(Bitmap img)
        {
            int maxWidth = 384; // HMK-072 사양
            using (var resized = ResizeImageWithRatio(img, maxWidth))
            {
                int width = resized.Width;
                int height = resized.Height;

                for (int y = 0; y < height; y += 8)
                {
                    int nL = width % 256;
                    int nH = width / 256;
                    byte mode = 0; // 8도트 단밀도

                    // ESC * m nL nH
                    byte[] header = new byte[] { 0x1B, 0x2A, mode, (byte)nL, (byte)nH };
                    _hw.Write(header);

                    // d1...dk 데이터: 한 줄(8픽셀 단위)씩 비트화
                    byte[] lineData = new byte[width];
                    for (int x = 0; x < width; x++)
                    {
                        byte b = 0;
                        for (int bit = 0; bit < 8; bit++)
                        {
                            int yy = y + bit;
                            if (yy >= height) continue;
                            Color px = resized.GetPixel(x, yy);
                            int gray = (px.R + px.G + px.B) / 3;
                            if (gray < 128)
                                b |= (byte)(1 << (7 - bit));
                        }
                        lineData[x] = b;
                    }
                    _hw.Write(lineData);

                    // 줄바꿈 (LF)
                    _hw.Write(new byte[] { 0x0A });
                }
            }
        }

        // 비율 유지 리사이즈 함수
        public static Bitmap ResizeImageWithRatio(Bitmap src, int maxWidth)
        {
            double ratio = (double)maxWidth / src.Width;
            int newWidth = maxWidth;
            int newHeight = (int)(src.Height * ratio);

            Bitmap dest = new Bitmap(newWidth, newHeight);
            using (Graphics g = Graphics.FromImage(dest))
            {
                g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                g.DrawImage(src, 0, 0, newWidth, newHeight);
            }
            return dest;
        }




        #endregion

        #region 컴포넌트 이벤트
        private void Write_Click(object sender, EventArgs e)
        {
            string buf = richTextBox1.Text;
            Console.WriteLine(_hw.printStr(buf));
        }

        private void Cut_Click(object sender, EventArgs e)
        {
            _hw.cut();
        }

        private void Func_Test_Click(object sender, EventArgs e)
        {
            //setAutoGetStatus();
            Console.WriteLine(_hw.printerStatus());

            //_hw.qrCode("www.naver.com", 3);

            //_hw.barCode("www.naver.com", 3);

            //PrintImage(new Bitmap(@"C:\Users\niaci\OneDrive\Dokumen\MoneyBox\1. 프로젝트\1. 키오스크\문서\GTF_머니박스환전키오스크_개발연동문서\영수증이미지\영수증이미지.jpg"));


            //// 1) 이미지 로드
            //var imgBytes = File.ReadAllBytes(@"C:\Users\niaci\Downloads\red-gerbera-flower-grayscale.jpg");

            //// 72mm급 HMK-072: 보통 512 또는 576 도트
            //var chunks = EscPosRasterGsV0.ToGsV0Chunks(
            //    imgBytes,
            //    maxWidthDots: 512,
            //    m: 0,                // 0:배율 1x, 1:가로2x, 2:세로2x, 3:가로세로2x
            //    gamma: 1.6,          // 서멀 헤드 특성 보정
            //    brightness: 1,       // 살짝 밝게
            //    contrast: 3,        // 대비 강화
            //    dither: DitherMode.FloydSteinberg // 자연스러운 계조
            //);

            //Console.WriteLine(chunks.Count);
            //// 3) 전송 (제조사 RAW 전송 함수 사용 예시)
            //foreach (var cmd in chunks)
            //{
            //    Console.WriteLine(BitConverter.ToString(cmd));
            //    _hw.cmd(cmd);
            //    System.Threading.Thread.Sleep(10); // 필요시 약간의 지연
            //}

        }
        #endregion
    }
}
