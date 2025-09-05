using Hwasung_Windows_SDK;
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Windows.Forms;

namespace RemoteTest_winform.Forms
{
    public enum BinarizeMode { Fixed, Otsu, AdaptiveTileMean }

    public static class MonoBmp1bpp
    {
        /// <summary>
        /// 임의의 이미지(JPG/PNG 등) 바이트 → 1bpp(단색) BMP 바이트
        /// </summary>
        /// <param name="imageBytes">원본 이미지 바이트</param>
        /// <param name="mode">이진화 방식</param>
        /// <param name="fixedThreshold">Fixed 모드 임계값(0~255)</param>
        /// <param name="tileSize">Adaptive 타일 크기(16~64 권장)</param>
        /// <param name="tileOffset">Adaptive 보정치(평균 - offset)</param>
        /// <param name="invert">흑/백 반전</param>
        public static byte[] To1bppBmpBytes(
            byte[] imageBytes,
            BinarizeMode mode = BinarizeMode.Otsu,
            int fixedThreshold = 128,
            int tileSize = 32,
            int tileOffset = 5,
            bool invert = false)
        {
            using (var ms = new MemoryStream(imageBytes))
            using (var srcImg = Image.FromStream(ms))
            {
                // 24bpp로 고정 렌더(안티앨리어싱/보간 제거)
                using (var src24 = new Bitmap(srcImg.Width, srcImg.Height, PixelFormat.Format24bppRgb))
                using (var g = Graphics.FromImage(src24))
                {
                    g.SmoothingMode = SmoothingMode.HighSpeed;
                    g.InterpolationMode = InterpolationMode.NearestNeighbor;
                    g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    g.Clear(Color.White);
                    g.DrawImage(srcImg, new Rectangle(0, 0, src24.Width, src24.Height));

                    // 그레이스케일 버퍼(0~255)
                    var gray = ToGrayBuffer(src24, out int w, out int h, out int[] hist);

                    // 임계값 결정
                    int threshold = fixedThreshold;
                    byte[] perTileThreshold = null; // Adaptive에서 타일별 임계값 저장

                    switch (mode)
                    {
                        case BinarizeMode.Otsu:
                            threshold = OtsuThreshold(hist, w * h);
                            break;
                        case BinarizeMode.AdaptiveTileMean:
                            perTileThreshold = BuildTileThresholds(gray, w, h, tileSize, tileOffset);
                            break;
                    }

                    // 1bpp 비트맵 생성
                    using (var mono = new Bitmap(w, h, PixelFormat.Format1bppIndexed))
                    {
                        var pal = mono.Palette;
                        pal.Entries[0] = Color.White;
                        pal.Entries[1] = Color.Black;
                        mono.Palette = pal;

                        var rect = new Rectangle(0, 0, w, h);
                        var data = mono.LockBits(rect, ImageLockMode.WriteOnly, PixelFormat.Format1bppIndexed);
                        try
                        {
                            unsafe
                            {
                                byte* dstBase = (byte*)data.Scan0;
                                int dstStride = data.Stride;

                                for (int y = 0; y < h; y++)
                                {
                                    byte* dstRow = dstBase + y * dstStride;

                                    // 행 전체를 흰색(0)으로 초기화
                                    for (int i = 0; i < dstStride; i++)
                                        dstRow[i] = 0;

                                    if (mode == BinarizeMode.AdaptiveTileMean)
                                    {
                                        int ty = y / tileSize;
                                        for (int x = 0; x < w; x++)
                                        {
                                            int tx = x / tileSize;
                                            int t = perTileThreshold[ty * ((w + tileSize - 1) / tileSize) + tx];
                                            bool isBlack = invert ? (gray[y * w + x] > t) : (gray[y * w + x] < t);
                                            if (isBlack)
                                                dstRow[x >> 3] |= (byte)(0x80 >> (x & 7));
                                        }
                                    }
                                    else
                                    {
                                        for (int x = 0; x < w; x++)
                                        {
                                            bool isBlack = invert ? (gray[y * w + x] > threshold) : (gray[y * w + x] < threshold);
                                            if (isBlack)
                                                dstRow[x >> 3] |= (byte)(0x80 >> (x & 7));
                                        }
                                    }
                                }
                            }
                        }
                        finally
                        {
                            mono.UnlockBits(data);
                        }

                        using (var outMs = new MemoryStream())
                        {
                            mono.Save(outMs, ImageFormat.Bmp);
                            return outMs.ToArray();
                        }
                    }
                }
            }
        }

        // --- 내부 도우미들 ---

        private static byte[] ToGrayBuffer(Bitmap bmp, out int w, out int h, out int[] hist256)
        {
            w = bmp.Width; h = bmp.Height;
            hist256 = new int[256];
            var buf = new byte[w * h];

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
                            byte B = row[x * 3 + 0];
                            byte G = row[x * 3 + 1];
                            byte R = row[x * 3 + 2];
                            int g = (R * 299 + G * 587 + B * 114 + 500) / 1000; // 0..255
                            buf[off + x] = (byte)g;
                            hist256[g]++;
                        }
                    }
                }
            }
            finally
            {
                bmp.UnlockBits(bd);
            }
            return buf;
        }

        private static int OtsuThreshold(int[] hist, int total)
        {
            long sum = 0;
            for (int i = 0; i < 256; i++) sum += (long)i * hist[i];

            long sumB = 0;
            int wB = 0;
            double maxVar = -1.0;
            int threshold = 128;

            for (int t = 0; t < 256; t++)
            {
                wB += hist[t];
                if (wB == 0) continue;
                int wF = total - wB; if (wF == 0) break;

                sumB += (long)t * hist[t];

                double mB = sumB / (double)wB;
                double mF = (sum - sumB) / (double)wF;
                double between = (double)wB * wF * (mB - mF) * (mB - mF);
                if (between > maxVar)
                {
                    maxVar = between;
                    threshold = t;
                }
            }
            return threshold;
        }

        // 타일 평균 기반 임계값(각 타일의 평균 - offset)
        private static byte[] BuildTileThresholds(byte[] gray, int w, int h, int tileSize, int offset)
        {
            int txCount = (w + tileSize - 1) / tileSize;
            int tyCount = (h + tileSize - 1) / tileSize;
            var thresholds = new byte[txCount * tyCount];

            for (int ty = 0; ty < tyCount; ty++)
            {
                int y0 = ty * tileSize;
                int y1 = Math.Min(h, y0 + tileSize);

                for (int tx = 0; tx < txCount; tx++)
                {
                    int x0 = tx * tileSize;
                    int x1 = Math.Min(w, x0 + tileSize);

                    long sum = 0; int cnt = 0;
                    for (int y = y0; y < y1; y++)
                    {
                        int off = y * w + x0;
                        for (int x = x0; x < x1; x++, off++)
                        {
                            sum += gray[off];
                        }
                    }
                    int mean = (cnt = (x1 - x0) * (y1 - y0)) == 0 ? 128 : (int)(sum / cnt);
                    int t = mean - offset;
                    if (t < 0) t = 0; if (t > 255) t = 255;
                    thresholds[ty * txCount + tx] = (byte)t;
                }
            }
            return thresholds;
        }
    }

    public partial class hwPrinter : Form
    {
        PrinterHwasung m_printer = null;

        public hwPrinter()
        {
            m_printer = new PrinterHwasung(10, 19200); // 포트 10, 보드레이트 19200으로 초기화
            InitializeComponent();

            m_printer.Open();
        }

        private void button1_Click(object sender, EventArgs e)
        {
            string szData = "\n\n\n";
            m_printer.PrintStr(szData);
        }

        private void button3_Click(object sender, EventArgs e)
        {
            // JPG 파일을 읽어 모노크롬(1bpp BMP 바이트)로
            byte[] jpg = File.ReadAllBytes(@"C:\Users\niaci\Downloads\123.png");

            // 1) Otsu 자동 임계값 (권장: 일반적인 QR/JPG)
            byte[] mono1 = MonoBmp1bpp.To1bppBmpBytes(jpg, BinarizeMode.Otsu);

            byte[] mono3 = MonoBmp1bpp.To1bppBmpBytes(
    jpg,
    mode: BinarizeMode.Fixed,
    fixedThreshold: 128);

            File.WriteAllBytes(@"C:\Users\niaci\Downloads\qr_1bpp.bmp", mono3);

            m_printer.printImage();
        }

        private void button2_Click(object sender, EventArgs e)
        {
            m_printer.Cut(0); // 0: Full Cut, 1: Partial Cut
        }

        private void button4_Click(object sender, EventArgs e)
        {
            m_printer.QRCode("https://maps.app.goo.gl/WHKRVwt7VRjCPR3G8?g_st=ipc", 1); // QR 코드 생성
            m_printer.PrintStr("\n\n\n");
            m_printer.QRCode("https://maps.app.goo.gl/WHKRVwt7VRjCPR3G8?g_st=ipc", 3); // QR 코드 생성
            m_printer.PrintStr("\n\n\n");
            m_printer.QRCode("https://maps.app.goo.gl/WHKRVwt7VRjCPR3G8?g_st=ipc", 5); // QR 코드 생성
            m_printer.PrintStr("\n\n\n");
            m_printer.QRCode("https://maps.app.goo.gl/WHKRVwt7VRjCPR3G8?g_st=ipc", 9); // QR 코드 생성
            m_printer.PrintStr("\n\n\n");
        }
    }

    internal class PrinterHwasung
    {
        private HW_API hw_api = new HW_API();

        private int m_nPort = 10;
        private int m_nBaudrate = 19200;
        private string m_szDeviceName = "HMK-072";

        private bool m_bIsOpened = false;

        public PrinterHwasung(int nPort, int nBaudrate)
        {
            m_nPort = nPort;
            m_nBaudrate = nBaudrate;
        }

        public int Open()
        {
            if (port_open(m_nPort, m_nBaudrate) == 1)
            {
                int nStatus = HW_API.printerStatus();

                prt_status((byte)nStatus);

                m_bIsOpened = true;

                return nStatus;
            }

            m_bIsOpened = false;

            return -1;
        }

        public void Close()
        {
            HW_API.printerClose();
        }

        public int GetStatus()
        {
            if (m_bIsOpened)
            {
                int nStatus = HW_API.printerStatus();

                //상태값
                prt_status((byte)nStatus);

                return nStatus;
            }

            return -1;
        }

        private int port_open(int nPort, int nBaudrate)
        {
            if (nPort == 0)
                return HW_API.printerOpen(hw_api.INT_USB, 0, m_szDeviceName, 0, 0); //USB
            else
                return HW_API.printerOpen(hw_api.INT_SERIAL, nPort, m_szDeviceName, 1, nBaudrate); //Serial            
        }

        private string prt_status(byte status)
        {
            string szStatus = "";

            switch (status)
            {
                case 0:
                    szStatus = ("Normal Status");
                    break;
                case 1:
                    szStatus = ("Paper out");
                    break;
                case 2:
                    szStatus = ("Head open");
                    break;
                case 3:
                    szStatus = ("Paper out && Head open");
                    break;
                case 4:
                    szStatus = ("Paper Jam");
                    break;
                case 5:
                    szStatus = ("Paper out && Paper Jam");
                    break;
                case 6:
                    szStatus = ("Head open && Paper Jam");
                    break;
                case 7:
                    szStatus = ("Paper out && Head open && Paper Jam");
                    break;
                case 8:
                    szStatus = ("Near End");
                    break;
                case 9:
                    szStatus = ("Paper out && Near end");
                    break;
                case 10:
                    szStatus = ("Head open && Near end");
                    break;
                case 11:
                    szStatus = ("Paper out && Head open && Near end");
                    break;
                case 12:
                    szStatus = ("Paper Jam && Near end");
                    break;
                case 13:
                    szStatus = ("Paper out && Paper Jam && Near end");
                    break;
                case 14:
                    szStatus = ("Head open && Paper Jam && Near end");
                    break;
                case 15:
                    szStatus = ("Paper out && Head open && Paper Jam && Near end");
                    break;
                case 16:
                    szStatus = ("Print Running");
                    break;
                case 32:
                    szStatus = ("Cutter Jam");
                    break;
            }

            Console.WriteLine($"PrinterHwasung : {szStatus}");

            return szStatus;
        }

        public void TextAlign(int nAlign)
        {
            if (m_bIsOpened)
            {
                HW_API.textAlign(nAlign);
            }
        }

        public void TextLmargin(int nMargin)
        {
            if (m_bIsOpened)
            {
                HW_API.textLmargin(nMargin);
            }
        }

        public void TextStyle(int nWidth, int nHeight, int nUnder, int nBold)
        {
            if (m_bIsOpened)
            {
                HW_API.textStyle(nWidth, nHeight, nUnder, nBold);
            }
        }

        public void Cut(int nType)
        {
            if (m_bIsOpened)
            {
                HW_API.cut(nType);
            }
        }

        public void PrintCmd(int nCmd)
        {
            if (m_bIsOpened)
            {
                HW_API.printCmd(nCmd);
            }
        }

        public void PrintStr(string szData)
        {
            if (m_bIsOpened)
            {
                HW_API.printStr(szData);
                HW_API.feedLine(1);
            }
        }

        public void FeedLine(int nLine)
        {
            HW_API.feedLine(nLine);
        }

        public void QRCode(String szData, int nVersion)
        {
            HW_API.qrCode(szData, nVersion);
        }

        public void PDF417(String szData, int nColumn)
        {
            HW_API.pdf417(szData, nColumn);
        }

        public void printImage()
        {
            string path = "";

            //using (OpenFileDialog ofd = new OpenFileDialog())
            //{
            //    ofd.Filter = "JPEG files (*.jpg;*.jpeg;*.png;*.bmp)|*.jpg;*.jpeg;*.png;*.bmp";
            //    if (ofd.ShowDialog() == DialogResult.OK)
            //    {
            //        string jpgPath = ofd.FileName;
            //        string bmpPath = System.IO.Path.ChangeExtension(jpgPath, ".bmp");

            //        using (Image img = Image.FromFile(jpgPath))
            //        {
            //            img.Save(bmpPath, ImageFormat.Bmp);
            //            path = bmpPath;
            //        }
            //    }
            //}

            if (m_bIsOpened)
            {
                path = @"C:\Users\niaci\Downloads\qr_1bpp.bmp";
                HW_API.printImage(0, path);
            }
        }
    }
}
