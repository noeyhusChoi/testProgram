using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using MoneyBoxLib;
using System.Linq;
using System.Xml.Linq;
using System.Reflection;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Text;
using System.Web.Routing;
using System.Globalization;
using System.Threading.Tasks;

namespace MoneyBoxProject
{
    public partial class FrmBase : Form
    {
        protected Mediator m_mediatorCurrent = null;

        protected bool m_bIsClosed = false;

        public enum SkinItemType
        {
            IMAGE,
            TEXT,
            BUTTON,
            NONE
        };

        protected string m_szSkinBase;
        protected string m_szSkinInfo;
        protected string m_szSkinLanguage = "KOR";

        protected Image m_imgBG = null;
        protected Image m_imgBG2 = null;

        private int m_nIsDebugMode = 0;
        private readonly List<ImageItem> m_listImages = new List<ImageItem>();
        private readonly List<TextItem> m_listTexts = new List<TextItem>();
        private readonly List<ButtonItem> m_listButtons = new List<ButtonItem>();

        protected Dictionary<string, Action<int>> m_actions = new Dictionary<string, Action<int>> { };

        private static DateTime m_dtLastClickTime = DateTime.MinValue;

        private System.Windows.Forms.Timer m_timerAskGoBackHome = null;
        private bool m_bAskGoHomeTimerRunning = false;
        private bool m_bUseAskGoHomeTimer = false;
        private int m_nAskGoHomeTimerLimit = 15;

        private System.Windows.Forms.Timer m_timerGoBackHome = null;
        private bool m_bGoHomeTimerRunning = false;

        protected FrmAskGoBackHome m_popupAskGoBackHome = null;

        protected Bitmap m_bitmapBranchQR = null;
        protected Bitmap m_bitmapBranchQRBase = null;
        protected Size m_sizeQR = new Size(96, 96);

        private System.Windows.Forms.Timer m_timerDateTime = null;

        private struct ImageItem
        {
            public int nIndex;
            public string szID;
            public Bitmap bitmapImage;
            public Rectangle rtPos;
        }

        private struct TextItem
        {
            public int nIndex;
            public string szID;
            public Bitmap bitmapIamge;
            public Rectangle rtPos;
        }

        private struct ButtonItem
        {
            public int nIndex;
            public string szID;
            public Bitmap bitmapImage;
            public Rectangle rtPos;
        }

        public FrmBase()
        {
            Log.Write(LogLevel.DEBUG, "[OPEN]", this.GetType().Name);

            m_mediatorCurrent = new Mediator();

            InitializeComponent();

            LoadBranchQR();
        }

        private void FrmBase_Load(object sender, EventArgs e)
        {
            // 현재 모니터의 해상도를 가져옵니다.
            Rectangle screenBounds = Screen.FromControl(this).Bounds;

            int screenWidth = screenBounds.Width;
            int screenHeight = screenBounds.Height;

            // 창의 크기가 모니터의 해상도보다 작은 경우에만 드래그 기능을 활성화합니다.
            if (this.Width < screenWidth && this.Height < screenHeight)
            {
            }
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            base.OnFormClosed(e);

            Log.Write(LogLevel.DEBUG, "[CLOSE]", this.GetType().Name);
        }

        public void SafeCall(Action action, Action<Exception> exceptionHandler = null)
        {
            if (action == null)
                throw new ArgumentNullException(nameof(action));

            try
            {
                if (this.InvokeRequired)
                {
                    this.Invoke(new Action(() =>
                    {
                        try
                        {
                            action();
                        }
                        catch (Exception ex)
                        {
                            exceptionHandler?.Invoke(ex);
                        }
                    }));
                }
                else
                {
                    action();
                }
            }
            catch (Exception ex)
            {
                exceptionHandler?.Invoke(ex);
            }
        }

        private void FrmBase_FormClosing(object sender, FormClosingEventArgs e)
        {
            m_bIsClosed = true;

            if (m_timerDateTime != null)
            {
                m_timerDateTime.Dispose();
                m_timerDateTime = null;
            }

            if (m_timerGoBackHome != null)
            {
                m_timerGoBackHome.Dispose();
                m_timerGoBackHome = null;
            }

            if (m_timerAskGoBackHome != null)
            {
                m_timerAskGoBackHome.Dispose();
                m_timerAskGoBackHome = null;
            }

            if (m_popupAskGoBackHome != null)
            {
                m_popupAskGoBackHome.Dispose();
                m_popupAskGoBackHome = null;
            }

            int nMax = m_listImages.Count;
            for (int i = 0; i < nMax; i++)
            {
                if (m_listImages[i].bitmapImage != null)
                {
                    m_listImages[i].bitmapImage.Dispose();
                }
            }

            nMax = m_listTexts.Count;
            for (int i = 0; i < nMax; i++)
            {
                if (m_listTexts[i].bitmapIamge != null)
                {
                    m_listTexts[i].bitmapIamge.Dispose();
                }
            }

            nMax = m_listButtons.Count;
            for (int i = 0; i < nMax; i++)
            {
                if (m_listButtons[i].bitmapImage != null)
                {
                    m_listButtons[i].bitmapImage.Dispose();
                }
            }

            if (m_imgBG != null)
                m_imgBG.Dispose();

            if (m_imgBG2 != null)
                m_imgBG2.Dispose();

            StopGoBackHomeTimer();

            if (m_bitmapBranchQR != null)
                m_bitmapBranchQR.Dispose();

            if (m_bitmapBranchQRBase != null)
                m_bitmapBranchQRBase.Dispose();
        }

        protected bool LoadSkinInfo(string szLangType)
        {
            m_szSkinLanguage = szLangType;

            JObject jobRoot = null;

            //파일에서 데이터 읽기
            try
            {
                if (File.Exists(m_szSkinInfo))
                {
                    string szJsonDta = System.IO.File.ReadAllText(m_szSkinInfo, Encoding.Default);
                    //Log.Write(LogLevel.DEBUG, "SysSkin", "Data", szJsonDta);
                    jobRoot = JObject.Parse(szJsonDta);
                }
                else
                {
                    Log.Write(LogLevel.ERROR, "Skin", "File not found!!!", m_szSkinInfo);
                    //MessageBox.Show("스킨파일이 없습니다. 어플리케이션을 종료 후 Shift 키를 누른 상태에서 어플리캐이션을 다시 시작하십시오.", "Money24h");
                    return false;
                }
            }
            catch (Exception e)
            {
                Log.Write(LogLevel.ERROR, "Skin", "File read", m_szSkinInfo + ", " + e.Message);
                return false;
            }

            if (jobRoot == null)
                return false;


            if (jobRoot.ContainsKey("Debug"))
            {
                m_nIsDebugMode = (int)jobRoot["Debug"];

                if (m_nIsDebugMode > 255)
                    m_nIsDebugMode = 1;
            }

            //언어별 정보
            if (!jobRoot.ContainsKey(szLangType))
            {
                Log.Write(LogLevel.ERROR, "Skin", "JSON language node not exist.");
                return false;
            }

            //세부내용
            try
            {
                JObject jobSub = (JObject)jobRoot[szLangType];

                if (jobSub.ContainsKey("Background"))
                {
                    string szBackground = (string)jobSub["Background"];
                    string szBGPath = m_szSkinBase + "\\" + szBackground;

                    //Log.Write(LogLevel.DEBUG, "Skin", "szBGPath", szBGPath);

                    m_imgBG = Bitmap.FromFile(szBGPath);
                }

                if (jobSub.ContainsKey("Background2"))
                {
                    string szBackground = (string)jobSub["Background2"];
                    string szBGPath = m_szSkinBase + "\\" + szBackground;

                    //Log.Write(LogLevel.DEBUG, "Skin", "szBGPath", szBGPath);

                    m_imgBG2 = Bitmap.FromFile(szBGPath);
                }

                if (jobSub.ContainsKey("Images"))
                {
                    JArray jArray = (JArray)jobSub["Images"];

                    for (int i = 0; i < jArray.Count; i++)
                    {
                        JObject aItem = (JObject)jArray[i];

                        ImageItem imageItem = new ImageItem();

                        if (aItem.ContainsKey("Index"))
                            imageItem.nIndex = (int)aItem["Index"];
                        else
                            imageItem.nIndex = -1;

                        if (aItem.ContainsKey("ID"))
                            imageItem.szID = (string)aItem["ID"];
                        else
                            imageItem.szID = "";

                        //Image
                        if (aItem.ContainsKey("Image"))
                        {
                            string szImg = (string)aItem["Image"];
                            string szImgPath = m_szSkinBase + "\\" + szImg;

                            imageItem.bitmapImage = (Bitmap)Bitmap.FromFile(szImgPath);
                        }

                        //Rect
                        int nX = (int)aItem["X"];
                        int nY = (int)aItem["Y"];
                        int nW = (int)aItem["W"];
                        int nH = (int)aItem["H"];

                        imageItem.rtPos = new Rectangle(nX, nY, nW, nH);

                        m_listImages.Add(imageItem);
                    }
                }

                if (jobSub.ContainsKey("Texts"))
                {
                    JArray jArray = (JArray)jobSub["Texts"];

                    for (int i = 0; i < jArray.Count; i++)
                    {
                        JObject aItem = (JObject)jArray[i];

                        TextItem textItem = new TextItem();

                        if (aItem.ContainsKey("Index"))
                            textItem.nIndex = (int)aItem["Index"];
                        else
                            textItem.nIndex = -1;

                        if (aItem.ContainsKey("ID"))
                            textItem.szID = (string)aItem["ID"];
                        else
                            textItem.szID = "";

                        //Image
                        if (aItem.ContainsKey("Image"))
                        {
                            string szImg = (string)aItem["Image"];
                            string szImgPath = m_szSkinBase + "\\" + szImg;

                            textItem.bitmapIamge = (Bitmap)Bitmap.FromFile(szImgPath);
                        }

                        //Rect
                        int nX = (int)aItem["X"];
                        int nY = (int)aItem["Y"];
                        int nW = (int)aItem["W"];
                        int nH = (int)aItem["H"];

                        textItem.rtPos = new Rectangle(nX, nY, nW, nH);

                        m_listTexts.Add(textItem);
                    }
                }

                if (jobSub.ContainsKey("Buttons"))
                {
                    JArray jArray = (JArray)jobSub["Buttons"];

                    for (int i = 0; i < jArray.Count; i++)
                    {
                        JObject aItem = (JObject)jArray[i];

                        ButtonItem buttonItem = new ButtonItem();

                        if (aItem.ContainsKey("Index"))
                            buttonItem.nIndex = (int)aItem["Index"];
                        else
                            buttonItem.nIndex = -1;

                        if (aItem.ContainsKey("ID"))
                            buttonItem.szID = (string)aItem["ID"];
                        else
                            buttonItem.szID = "";

                        //Image
                        if (aItem.ContainsKey("Image"))
                        {
                            string szImg = (string)aItem["Image"];
                            string szImgPath = m_szSkinBase + "\\" + szImg;

                            buttonItem.bitmapImage = (Bitmap)Bitmap.FromFile(szImgPath);
                        }

                        //Rect
                        int nX = (int)aItem["X"];
                        int nY = (int)aItem["Y"];
                        int nW = (int)aItem["W"];
                        int nH = (int)aItem["H"];

                        buttonItem.rtPos = new Rectangle(nX, nY, nW, nH);

                        m_listButtons.Add(buttonItem);
                    }
                }
            }
            catch (Exception e)
            {
                Log.Write(LogLevel.ERROR, "Skin", "JSON parse", m_szSkinInfo + ", " + e.Message);
                return false;
            }


            Rectangle rtOut;
            if (GetItemRect(SkinItemType.IMAGE, "ID_BRANCH_QR", out rtOut))
            {
                m_timerDateTime = new System.Windows.Forms.Timer();
                m_timerDateTime.Interval = 1000;
                m_timerDateTime.Tick += DateTimeTimer_Tick;
                m_timerDateTime.Start();
            }

            return true;
        }

        private void LoadBranchQR()
        {
            try
            {
                string szQRPath = "Skins\\Common\\Branch_QR.png";

                if (File.Exists(szQRPath))
                {
                    m_bitmapBranchQR = new Bitmap(szQRPath);

                    szQRPath = "Skins\\Common\\Branch_QRBase.png";

                    if (File.Exists(szQRPath))
                        m_bitmapBranchQRBase = new Bitmap(szQRPath);
                }
            }
            catch (Exception)
            {
            }
        }

        public int CheckItemPtInRect(Point point, out SkinItemType nType, out string szID)
        {
            int nMax = m_listButtons.Count();

            for (int i = 0; i < nMax; i++)
            {
                if (m_listButtons[i].rtPos.Contains(point))
                {
                    nType = SkinItemType.BUTTON;
                    szID = m_listButtons[i].szID;
                    return i;
                }
            }

            nMax = m_listTexts.Count();

            for (int i = 0; i < nMax; i++)
            {
                if (m_listTexts[i].rtPos.Contains(point))
                {
                    nType = SkinItemType.TEXT;
                    szID = m_listTexts[i].szID;
                    return i;
                }
            }

            nMax = m_listImages.Count();

            for (int i = 0; i < nMax; i++)
            {
                if (m_listImages[i].rtPos.Contains(point))
                {
                    nType = SkinItemType.IMAGE;
                    szID = m_listImages[i].szID;
                    return i;
                }
            }

            nType = SkinItemType.NONE;
            szID = "";
            return -1;
        }

        public virtual void OnItemClick(SkinItemType nType, int nIndex, string szID)
        {
            if (IsDoubleClick())
                return;

            if (m_actions.TryGetValue(szID, out Action<int> action))
            {
                action(nIndex);
            }
            else
            {

            }
        }

        protected bool IsDoubleClick()
        {
            DateTime crtTime = DateTime.Now;

            TimeSpan tsElapsedTime = crtTime - m_dtLastClickTime;

            if ((double)tsElapsedTime.TotalMilliseconds < SystemInformation.DoubleClickTime)
                return true;

            m_dtLastClickTime = crtTime;

            return false;
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            if (m_popupAskGoBackHome != null)
            {
                m_popupAskGoBackHome.CheckItemPtInRect(new Point(e.X, e.Y));
                return;
            }

            if (e.Button == MouseButtons.Left)
            {
                try
                {
                    SkinItemType nType;
                    string szID;

                    int nIndex = CheckItemPtInRect(new Point(e.X, e.Y), out nType, out szID);
                    if (nIndex != -1)
                        OnItemClick(nType, nIndex, szID);
                }
                catch (Exception ex)
                {
                    Log.Write(LogLevel.ERROR, "OnMouseClick", ex.Message);
                }
            }

            RestartGoBackHomeTimer();
        }

        private void DrawItemForDebug(Graphics g, Rectangle rtPos, string szText)
        {
            using (Font font = new Font("Arial", 10, FontStyle.Bold))
            using (Brush textBrush = new SolidBrush(Color.Red))
            using (StringFormat format = new StringFormat()
            {
                Alignment = StringAlignment.Center,
                LineAlignment = StringAlignment.Center
            })
            {
                using (Pen pen = new Pen(Color.Red, 1))
                {
                    if (m_nIsDebugMode > 1)
                    {
                        using (Brush brush = new SolidBrush(Color.FromArgb(m_nIsDebugMode, Color.White)))
                            g.FillRectangle(brush, rtPos);
                    }

                    g.DrawRectangle(pen, rtPos);
                    g.DrawString(szText, font, textBrush, rtPos, format);
                }
            }
        }

        protected void DrawButtonRoundRect(Graphics g, Rectangle rect, Color colorBG)
        {
            int borderRadius = 20;
            using (GraphicsPath path = new GraphicsPath())
            {
                path.AddArc(rect.X, rect.Y, borderRadius, borderRadius, 180, 90);
                path.AddArc(rect.X + rect.Width - borderRadius, rect.Y, borderRadius, borderRadius, 270, 90);
                path.AddArc(rect.X + rect.Width - borderRadius, rect.Y + rect.Height - borderRadius, borderRadius, borderRadius, 0, 90);
                path.AddArc(rect.X, rect.Y + rect.Height - borderRadius, borderRadius, borderRadius, 90, 90);
                path.CloseFigure();

                using (SolidBrush brush = new SolidBrush(colorBG))
                    g.FillPath(brush, path);
            }
        }
        protected void DrawButtonRoundRect2(Graphics g, Rectangle rect, Color colorBG, Color colorLine)
        {
            int borderRadius = 20;
            using (GraphicsPath path = new GraphicsPath())
            {
                path.AddArc(rect.X, rect.Y, borderRadius, borderRadius, 180, 90);
                path.AddArc(rect.X + rect.Width - borderRadius, rect.Y, borderRadius, borderRadius, 270, 90);
                path.AddArc(rect.X + rect.Width - borderRadius, rect.Y + rect.Height - borderRadius, borderRadius, borderRadius, 0, 90);
                path.AddArc(rect.X, rect.Y + rect.Height - borderRadius, borderRadius, borderRadius, 90, 90);
                path.CloseFigure();

                using (SolidBrush brush = new SolidBrush(colorBG))
                    g.FillPath(brush, path);

                using (Pen pen = new Pen(colorLine, 3))
                    g.DrawPath(pen, path);
            }
        }

        protected void DrawButtonString(Graphics g, string szText, float fSize, Rectangle rtOut, Color colorText)
        {
            DrawSingleLineString(g, szText, FontType.Bold, fSize, colorText, rtOut,
                StringAlignment.Center, StringAlignment.Center);
        }

        protected void DrawRoundRect(Graphics g, Rectangle rect, Color colorBG, Color colorLine)
        {
            int borderRadius = 20;
            using (GraphicsPath path = new GraphicsPath())
            {
                path.AddArc(rect.X, rect.Y, borderRadius, borderRadius, 180, 90);
                path.AddArc(rect.X + rect.Width - borderRadius, rect.Y, borderRadius, borderRadius, 270, 90);
                path.AddArc(rect.X + rect.Width - borderRadius, rect.Y + rect.Height - borderRadius, borderRadius, borderRadius, 0, 90);
                path.AddArc(rect.X, rect.Y + rect.Height - borderRadius, borderRadius, borderRadius, 90, 90);
                path.CloseFigure();

                using (SolidBrush brush = new SolidBrush(colorBG))
                    g.FillPath(brush, path);

                using (Pen pen = new Pen(colorLine, 2))
                    g.DrawPath(pen, path);
            }
        }

        protected void DrawRoundRect2(Graphics g, Rectangle rect, Color colorLine)
        {
            int borderRadius = 20;
            using (GraphicsPath path = new GraphicsPath())
            {
                path.AddArc(rect.X, rect.Y, borderRadius, borderRadius, 180, 90);
                path.AddArc(rect.X + rect.Width - borderRadius, rect.Y, borderRadius, borderRadius, 270, 90);
                path.AddArc(rect.X + rect.Width - borderRadius, rect.Y + rect.Height - borderRadius, borderRadius, borderRadius, 0, 90);
                path.AddArc(rect.X, rect.Y + rect.Height - borderRadius, borderRadius, borderRadius, 90, 90);
                path.CloseFigure();

                using (Pen pen = new Pen(colorLine, 2))
                    g.DrawPath(pen, path);
            }
        }

        public enum FontType
        {
            Thin = 0x0,
            Light,
            Regular,
            Medium,
            SemiBold,
            Bold,
            ExtraBold,
            Black,
        }

        /*
        private (string Text, FontStyle Style) GetFontName(FontType eFontType)
        {
            string szFontName = "Pretendard";
            FontStyle fontStyle = FontStyle.Regular;

            if (eFontType == FontType.Light)
                szFontName += " Light";
            else if (eFontType == FontType.Regular)
                fontStyle = FontStyle.Regular;
            else if (eFontType == FontType.Medium)
                szFontName += " Medium";
            else if (eFontType == FontType.SemiBold)
                szFontName += " SemiBold";
            else if (eFontType == FontType.Bold)
                fontStyle = FontStyle.Bold;
            else
                szFontName += " ExtraBold";

            return (szFontName, fontStyle);
        }
        */

        private (string Text, FontStyle Style) GetFontName(FontType eFontType)
        {
            string szFontName = "Noto Sans CJK KR";
            FontStyle fontStyle = FontStyle.Regular;

            if (eFontType == FontType.Light)
                szFontName += " Light";
            else if (eFontType == FontType.Regular)
                fontStyle = FontStyle.Regular;
            else if (eFontType == FontType.Medium)
                szFontName += " Medium";
            else if (eFontType == FontType.SemiBold)
                fontStyle = FontStyle.Bold;
            else if (eFontType == FontType.Bold)
                fontStyle = FontStyle.Bold;
            else
                szFontName += " Black";

            return (szFontName, fontStyle);
        }

        protected void DrawSingleLineString(Graphics g, string szText, FontType eFontType, float fSize, Color color, Rectangle rtOut, StringAlignment alignment_h = StringAlignment.Near, StringAlignment alignment_v = StringAlignment.Center)
        {
            (string szFontName, FontStyle fontStyle) = GetFontName(eFontType);

            using (Font font = new Font(szFontName, fSize, fontStyle))
            using (Brush textBrush = new SolidBrush(color))
            using (StringFormat format = new StringFormat()
            {
                Alignment = alignment_h,
                LineAlignment = alignment_v
            })
            {
                g.DrawString(szText, font, textBrush, rtOut, format);
            }
        }

        public Rectangle MeasureDrawSingleLineString(Graphics g, string szText, FontType eFontType, float fSize, Rectangle rtOut, StringAlignment alignment_h = StringAlignment.Near, StringAlignment alignment_v = StringAlignment.Center)
        {
            (string szFontName, FontStyle fontStyle) = GetFontName(eFontType);

            using (Font font = new Font(szFontName, fSize, fontStyle))
            using (StringFormat format = new StringFormat()
            {
                Alignment = alignment_h,
                LineAlignment = alignment_v,
                FormatFlags = StringFormatFlags.NoWrap // 단일 라인 보장
            })
            {
                // 텍스트 크기 측정
                SizeF textSize = g.MeasureString(szText, font, rtOut.Size, format);

                // 텍스트가 그려질 위치 계산
                float x, y;
                switch (alignment_h)
                {
                    case StringAlignment.Near:
                        x = rtOut.X;
                        break;
                    case StringAlignment.Center:
                        x = rtOut.X + (rtOut.Width - textSize.Width) / 2;
                        break;
                    case StringAlignment.Far:
                        x = rtOut.X + rtOut.Width - textSize.Width;
                        break;
                    default:
                        x = rtOut.X;
                        break;
                }

                switch (alignment_v)
                {
                    case StringAlignment.Near:
                        y = rtOut.Y;
                        break;
                    case StringAlignment.Center:
                        y = rtOut.Y + (rtOut.Height - textSize.Height) / 2;
                        break;
                    case StringAlignment.Far:
                        y = rtOut.Y + rtOut.Height - textSize.Height;
                        break;
                    default:
                        y = rtOut.Y;
                        break;
                }

                // 그려진 텍스트의 경계 반환
                return new Rectangle((int)x, (int)y, (int)textSize.Width, (int)textSize.Height);
            }
        }

        public Rectangle DrawSingleLineString_Measure(Graphics g, string szText, FontType eFontType, float fSize, Color color, Rectangle rtOut, StringAlignment alignment_h = StringAlignment.Near, StringAlignment alignment_v = StringAlignment.Center)
        {
            (string szFontName, FontStyle fontStyle) = GetFontName(eFontType);

            using (Font font = new Font(szFontName, fSize, fontStyle))
            using (Brush textBrush = new SolidBrush(color))
            using (StringFormat format = new StringFormat()
            {
                Alignment = alignment_h,
                LineAlignment = alignment_v,
                FormatFlags = StringFormatFlags.NoWrap // 단일 라인 보장
            })
            {
                // 텍스트 크기 측정
                SizeF textSize = g.MeasureString(szText, font, rtOut.Size, format);

                // 텍스트가 그려질 위치 계산
                float x, y;
                switch (alignment_h)
                {
                    case StringAlignment.Near:
                        x = rtOut.X;
                        break;
                    case StringAlignment.Center:
                        x = rtOut.X + (rtOut.Width - textSize.Width) / 2;
                        break;
                    case StringAlignment.Far:
                        x = rtOut.X + rtOut.Width - textSize.Width;
                        break;
                    default:
                        x = rtOut.X;
                        break;
                }

                switch (alignment_v)
                {
                    case StringAlignment.Near:
                        y = rtOut.Y;
                        break;
                    case StringAlignment.Center:
                        y = rtOut.Y + (rtOut.Height - textSize.Height) / 2;
                        break;
                    case StringAlignment.Far:
                        y = rtOut.Y + rtOut.Height - textSize.Height;
                        break;
                    default:
                        y = rtOut.Y;
                        break;
                }

                // 텍스트 그리기
                g.DrawString(szText, font, textBrush, rtOut, format);

                // 그려진 텍스트의 경계 반환
                return new Rectangle((int)x, (int)y, (int)textSize.Width, (int)textSize.Height);
            }
        }

        protected void DrawMultiLineString(Graphics g, string szText, FontType eFontType, float fSize, Color color, Rectangle rtOut, StringAlignment alignment_h = StringAlignment.Near, StringAlignment alignment_v = StringAlignment.Center)
        {
            (string szFontName, FontStyle fontStyle) = GetFontName(eFontType);

            using (Font font = new Font(szFontName, fSize, fontStyle))
            using (Brush textBrush = new SolidBrush(color))
            using (StringFormat format = new StringFormat()
            {
                Alignment = alignment_h,
                LineAlignment = StringAlignment.Near, // 개별 줄 정렬을 위해 Near 사용
                FormatFlags = StringFormatFlags.NoClip
            })
            {
                format.Trimming = StringTrimming.Word;
                format.FormatFlags &= ~StringFormatFlags.NoWrap;

                szText = szText.Replace("\\n", "\n");

                // 수동 줄 간격 조정
                string[] lines = szText.Split('\n');
                float lineHeight = font.GetHeight(g) * (float)0.8;
                float totalHeight = lineHeight * lines.Length;
                float y;

                if (alignment_v == StringAlignment.Center)
                    y = rtOut.Top + (rtOut.Height - totalHeight) / 2;
                else if (alignment_v == StringAlignment.Far)
                    y = rtOut.Bottom - totalHeight;
                else
                    y = rtOut.Top;

                foreach (string line in lines)
                {
                    RectangleF lineRect = new RectangleF(rtOut.Left, y, rtOut.Width, lineHeight);
                    g.DrawString(line, font, textBrush, lineRect, format);
                    y += lineHeight;

                    // 영역 초과 시 종료
                    if (y > rtOut.Bottom) break;
                }
            }
        }

        private void DrawCurrentDate(Graphics g, string szText, Rectangle rtText)
        {
            DrawSingleLineString(g, szText, FontType.Medium, 17, Color.FromArgb(255, 0xFF, 0xFF, 0xFF), rtText, StringAlignment.Far, StringAlignment.Center);
        }

        private void DrawCurrentTime(Graphics g, string szText, Rectangle rtText)
        {
            DrawSingleLineString(g, szText, FontType.Medium, 23, Color.FromArgb(255, 0xFF, 0xFF, 0xFF), rtText, StringAlignment.Near, StringAlignment.Center);
        }

        private void DateTimeTimer_Tick(object sender, EventArgs e)
        {
            Rectangle rtTime = new Rectangle(ClientSize.Width - 500, ClientSize.Height - 95, 500, 95);
            Invalidate(rtTime);
        }

        protected override void OnPaint(PaintEventArgs pea)
        {
            base.OnPaint(pea);

            SuspendLayout();

            Graphics g = pea.Graphics;

            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.TextRenderingHint = TextRenderingHint.AntiAlias;

            if (m_imgBG != null)
            {
                g.DrawImage(m_imgBG, new Rectangle(0, 0, ClientSize.Width, ClientSize.Height));
            }

            int nMax = m_listImages.Count;
            for (int i = 0; i < nMax; i++)
            {
                if (m_listImages[i].bitmapImage != null)
                    g.DrawImage(m_listImages[i].bitmapImage, m_listImages[i].rtPos);

                if (m_nIsDebugMode > 0)
                    DrawItemForDebug(g, m_listImages[i].rtPos, m_listImages[i].szID);
            }

            nMax = m_listTexts.Count;
            for (int i = 0; i < nMax; i++)
            {
                if (m_listTexts[i].bitmapIamge != null)
                    g.DrawImage(m_listTexts[i].bitmapIamge, m_listTexts[i].rtPos);

                if (m_nIsDebugMode > 0)
                    DrawItemForDebug(g, m_listTexts[i].rtPos, m_listTexts[i].szID);
            }

            nMax = m_listButtons.Count;
            for (int i = 0; i < nMax; i++)
            {
                if (m_listButtons[i].bitmapImage != null)
                    g.DrawImage(m_listButtons[i].bitmapImage, m_listButtons[i].rtPos);

                if (m_nIsDebugMode > 0)
                    DrawItemForDebug(g, m_listButtons[i].rtPos, m_listButtons[i].szID);
            }

            //QR이미지가 있을때 적용
            Rectangle rtOut;
            if (GetItemRect(SkinItemType.IMAGE, "ID_BRANCH_QR", out rtOut))
            {
                //국가권 이미지
                if (m_bitmapBranchQR != null)
                {
                    g.DrawImage(m_bitmapBranchQRBase, rtOut);

                    rtOut.X += 2;
                    rtOut.Y += 2;
                    rtOut.Width = m_sizeQR.Width;
                    rtOut.Height = m_sizeQR.Height;

                    g.DrawImage(m_bitmapBranchQR, rtOut);
                }
            }

            //날짜/시간 표시
            if (m_timerDateTime != null)
            {
                DateTime date = DateTime.Now;

                //날짜 표시
                string szMonth = date.ToString("MMM", new CultureInfo("en-US")).ToUpper();
                string szDay = date.ToString("ddd", new CultureInfo("en-US")).ToUpper();
                string szCurrentDate = $"{date:yyyy}.{date:MM}({szMonth}).{date:dd}. {szDay}";

                Rectangle rtDate = new Rectangle(ClientSize.Width - 500, ClientSize.Height - 97, 290, 95);
                DrawCurrentDate(g, szCurrentDate, rtDate);

                //시간 표시
                string szCurrentTime = date.ToString("HH:mm:ss");

                Rectangle rtTime = new Rectangle(ClientSize.Width - 205, ClientSize.Height - 99, 200, 95);
                DrawCurrentTime(g, szCurrentTime, rtTime);
            }

            ResumeLayout(true);
        }

        private void OnPopupAskGoBackHome_Close(object sender, bool value)
        {
            if (m_popupAskGoBackHome != null)
            {
                m_popupAskGoBackHome.Dispose();
                m_popupAskGoBackHome = null;
            }

            if (m_timerAskGoBackHome != null)
            {
                m_timerAskGoBackHome.Dispose();
                m_timerAskGoBackHome = null;

                m_bAskGoHomeTimerRunning = false;
            }

            if (value)
            {
                RestartGoBackHomeTimer(true);
            }
            else
            {
                if (m_bIsClosed != true)
                { 
                    m_bIsClosed = true;

                    if (SysInfo.m_mediatorMain != null)
                        SysInfo.m_mediatorMain.RaiseGoBackHomeEvent(sender, EventArgs.Empty);
                }
            }

            UpdateUI();
        }

        public bool OnShowAskGoBackHome()
        {
            try
            {
                if (m_popupAskGoBackHome != null)
                    return false;

                m_popupAskGoBackHome = new FrmAskGoBackHome(this, SysSkin.Root + "\\Home", "\\AskGoBackHome_Skin.json");
                if (m_popupAskGoBackHome.LoadSkinInfo(SysInfo.m_szSelectLanguage) != true)
                    return false;
                                
                m_popupAskGoBackHome.PopupCloseEvent += OnPopupAskGoBackHome_Close;

                m_popupAskGoBackHome.SetRemainSec(m_nAskGoHomeTimerLimit);

                SetAskGoBackHomeTimer();

                UpdateUI();                
            }
            catch (Exception ex)
            {
                Log.Write(LogLevel.ERROR, "OnShowSell1_1 Exception", ex.Message);
            }

            return true;
        }

        protected void UpdateUI()
        {
            try
            {
                if (InvokeRequired)
                {
                    Invoke(new Action(UpdateUI));
                    return;
                }

                Invalidate();
            }
            catch (Exception)
            {
              
            }            
        }

        protected void UpdateUI(Rectangle rc)
        {
            try
            {
                if (InvokeRequired)
                {
                    Invoke(new Action(() => UpdateUI(rc)));
                    return;
                }

                Invalidate(rc);
            }
            catch (Exception)
            {
              
            } 
        }

        protected bool GetItemRect(SkinItemType skinItemType, string szID, out Rectangle rtOut)
        {
            switch(skinItemType)
            {
                case SkinItemType.IMAGE:
                    {
                        int nMax = m_listImages.Count;
                        for (int i = 0; i < nMax; i++)
                        {
                            if (m_listImages[i].szID == szID)
                            {
                                rtOut = m_listImages[i].rtPos;
                                return true;
                            }
                        }
                    }
                    break;
                case SkinItemType.TEXT:
                    {
                        int nMax = m_listTexts.Count;
                        for (int i = 0; i < nMax; i++)
                        {
                            if (m_listTexts[i].szID == szID)
                            {
                                rtOut = m_listTexts[i].rtPos;
                                return true;
                            }
                        }
                    }
                    break;
                case SkinItemType.BUTTON:
                    {
                        int nMax = m_listButtons.Count;
                        for (int i = 0; i < nMax; i++)
                        {
                            if (m_listButtons[i].szID == szID)
                            {
                                rtOut = m_listButtons[i].rtPos;
                                return true;
                            }
                        }
                    }
                    break;
            }

            rtOut = new Rectangle(0, 0, 0, 0);

            return false;
        }

        protected bool GetItemRect(SkinItemType skinItemType, int nIndex, out Rectangle rtOut)
        {
            switch (skinItemType)
            {
                case SkinItemType.IMAGE:
                    {
                        int nMax = m_listImages.Count;
                        if(nIndex >=0 && nIndex < nMax)
                        {
                            rtOut = m_listImages[nIndex].rtPos;
                            return true;                          
                        }
                    }
                    break;
                case SkinItemType.TEXT:
                    {
                        int nMax = m_listTexts.Count;
                        if (nIndex >=0 && nIndex < nMax)
                        {
                            rtOut = m_listTexts[nIndex].rtPos;
                            return true;
                        }
                    }
                    break;
                case SkinItemType.BUTTON:
                    {
                        int nMax = m_listButtons.Count;
                        if (nIndex >=0 && nIndex < nMax)
                        {
                            rtOut = m_listButtons[nIndex].rtPos;
                            return true;
                        }
                    }
                    break;
            }

            rtOut = new Rectangle(0, 0, 0, 0);

            return false;
        }

        public void SetCursorBusy(bool busy)
        {
            if (this.InvokeRequired)
            {
                try
                {
                    this.Invoke(new Action<bool>(SetCursorBusy), busy);
                }
                catch 
                { 

                }                
            }
            else
            {
                this.Cursor = busy ? Cursors.WaitCursor : Cursors.Default;
            }
        }

        private void AskGoBackHomeTimer_Tick(object sender, EventArgs e)
        {
            m_nAskGoHomeTimerLimit -= 1;

            if (m_popupAskGoBackHome != null)
                m_popupAskGoBackHome.SetRemainSec(m_nAskGoHomeTimerLimit);

            if (m_nAskGoHomeTimerLimit <= 0)
            {
                if (m_timerAskGoBackHome != null)
                {
                    m_timerAskGoBackHome.Dispose();
                    m_timerAskGoBackHome = null;
                }

                if (m_bAskGoHomeTimerRunning)
                {
                    if (m_timerGoBackHome != null)
                    {
                        m_timerGoBackHome.Dispose();
                        m_timerGoBackHome = null;

                        if (m_bIsClosed != true)
                        {
                            m_bIsClosed = true;

                            if (SysInfo.m_mediatorMain != null)
                                SysInfo.m_mediatorMain.RaiseGoBackHomeEvent(sender, EventArgs.Empty);
                        }
                    }
                }
            }

            UpdateUI();
        }

        protected void SetAskGoBackHomeTimer(int nLimitSec = 15)
        {
            if (m_timerAskGoBackHome != null)
                return;

            m_timerAskGoBackHome = new System.Windows.Forms.Timer();
            m_timerAskGoBackHome.Interval = 1000;
            m_timerAskGoBackHome.Tick += AskGoBackHomeTimer_Tick;
            m_timerAskGoBackHome.Start();

            m_bAskGoHomeTimerRunning = true;

            m_nAskGoHomeTimerLimit = nLimitSec;
        }

        private void GoBackHomeTimer_Tick(object sender, EventArgs e)
        {
            if (m_bUseAskGoHomeTimer)
            {
                StopGoBackHomeTimer();

                if (OnShowAskGoBackHome() != true)
                {
                    if (m_bIsClosed != true)
                    {
                        m_bIsClosed = true;

                        if (SysInfo.m_mediatorMain != null)
                            SysInfo.m_mediatorMain.RaiseGoBackHomeEvent(sender, EventArgs.Empty);
                    }
                }
            }
            else
            {
                if (m_timerGoBackHome != null)
                {
                    m_timerGoBackHome.Dispose();
                    m_timerGoBackHome = null;

                    if (m_bGoHomeTimerRunning)
                    {
                        if (m_bIsClosed != true)
                        {
                            m_bIsClosed = true;

                            if (SysInfo.m_mediatorMain != null)
                                SysInfo.m_mediatorMain.RaiseGoBackHomeEvent(sender, EventArgs.Empty);
                        }
                    }
                }
            }
        }

        protected void SetGoBackHomeTimer(bool bShowAskGoHome = true, int nInterval = 30000)
        {
            if (m_timerGoBackHome != null)
                return;

            m_timerGoBackHome = new System.Windows.Forms.Timer();
            m_timerGoBackHome.Interval = nInterval;
            m_timerGoBackHome.Tick += GoBackHomeTimer_Tick;
            m_timerGoBackHome.Start();

            m_bGoHomeTimerRunning = true;

            m_bUseAskGoHomeTimer = bShowAskGoHome;

            //거래 타입이 있어야 AskGoHomeTimer 사용
            TransactionResult transactionResult = SysInfo.GetTransactionResult();
            if (transactionResult == null)
                m_bUseAskGoHomeTimer = false;
        }

        protected void StopGoBackHomeTimer()
        {
            if (m_timerAskGoBackHome != null)
            {
                m_timerAskGoBackHome.Dispose();
                m_timerAskGoBackHome = null;
            }

            if (m_popupAskGoBackHome != null)
            {
                m_popupAskGoBackHome.Dispose();
                m_popupAskGoBackHome = null;
            }

            if (m_timerGoBackHome != null)
                m_timerGoBackHome.Stop();

            m_bGoHomeTimerRunning = false;
        }

        public bool CheckEnableAskGoBackHomeTimer()
        {
            return (m_timerAskGoBackHome != null);
        }

        protected void RestartGoBackHomeTimer(bool bForceStart = false)
        {
            if (bForceStart != true)
            {
                if (m_bGoHomeTimerRunning != true)
                    return;
            }

            if (m_timerGoBackHome != null)
            {
                m_timerGoBackHome.Stop();
                m_timerGoBackHome.Start();

                m_bGoHomeTimerRunning = true;
            }
        }

        protected async void DelayDisposeForm(Form frmWnd, int nDelay = 200)
        {
            try
            {
                await Task.Delay(nDelay);

                Invoke((MethodInvoker)delegate
                {
                    if (frmWnd != null && !frmWnd.IsDisposed)
                    {
                        frmWnd.Close();
                        frmWnd.Dispose();
                    }
                });
            }
            catch (Exception ex)
            {
                Log.Write(LogLevel.DEBUG, $"{this.GetType().Name}:DelayDisposeForm", ex.Message);
            }
        }
    }
}
