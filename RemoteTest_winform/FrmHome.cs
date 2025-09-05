using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Globalization;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows.Forms;
using MoneyBoxLib;

namespace MoneyBoxProject
{
    public partial class FrmHome : FrmBase
    {
        public string AppVer = "";

        private string m_szSelectLanguage = "ENG";

        public FrmHome(Mediator mediator, string szLang)
        {
            SysInfo.m_mediatorMain = mediator;

            m_szSelectLanguage = szLang;

            m_mediatorCurrent.RequestActionEvent += ProcRequestAction;

            m_szSkinBase = SysSkin.Root + "\\Home";
            m_szSkinInfo = m_szSkinBase + "\\Home_Skin.json";
            
            LoadSkinInfo(szLang);

            InitializeComponent();

            CreateActions();

            AppVer = Assembly.GetExecutingAssembly().GetName().Version.ToString();

            if (SysInfo.m_szSelectLanguage != SysInfo.m_szDefaultLanguage)
                SetGoBackHomeTimer(false);

            this.KeyDown += new KeyEventHandler(FrmHome_KeyDown);
            string x = m_szSkinBase + "\\test.mp4";
            //172, "Y": 79, "W": 1578, "H": 517
            MoneyBoxLib.VideoRenderer videoRenderer = new MoneyBoxLib.VideoRenderer(x, new Rectangle(0, 0, 1920, 980), this);
            videoRenderer.Start();
        }

        private void FrmHome_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.F5)
            {
                SysInfo.m_mediatorMain.RaiseShowEnvironmentEvent(this, EventArgs.Empty);
            }
        }

        private void FrmHome_FormClosing(object sender, FormClosingEventArgs e)
        {
               
        }

        private void FrmHome_Load(object sender, EventArgs e)
        {

        }

        public void CreateActions()
        {
            m_actions.Add("ID_ENG", OnButtonClickENG);
            m_actions.Add("ID_CHS", OnButtonClickCHS);
            m_actions.Add("ID_CHT", OnButtonClickCHT);
            m_actions.Add("ID_JPN", OnButtonClickJPN);
            m_actions.Add("ID_KOR", OnButtonClickKOR);

            m_actions.Add("ID_CLOSE", OnButtonClickClose);
        }
                        
        private void ChangeLanguage(int nLang)
        {
            MoneyBoxLib.SoundControl.SoundCtrl["Click"].Play();

            SysInfo.m_mediatorMain.RaiseRequestActionEvent(this, new RequestActionEventArgs(RequestAction.ReqAction_SelectLanguage_Home, nLang));
        }

        private void OnButtonClickENG(int nIndex)
        {
            ChangeLanguage((int)SelectLanguasge.LANG_ENG);
        }

        private void OnButtonClickCHS(int nIndex)
        {
            ChangeLanguage((int)SelectLanguasge.LANG_CHS);
        }

        private void OnButtonClickCHT(int nIndex)
        {
            ChangeLanguage((int)SelectLanguasge.LANG_CHT);
        }

        private void OnButtonClickJPN(int nIndex)
        {
            ChangeLanguage((int)SelectLanguasge.LANG_JPN);
        }

        private void OnButtonClickKOR(int nIndex)
        {
            ChangeLanguage((int)SelectLanguasge.LANG_KOR);
        }

        private void OnButtonClickClose(int nIndex)
        {
            if (m_bIsClosed)
                return;

            m_bIsClosed = true;

            MoneyBoxLib.SoundControl.SoundCtrl["Click"].Play();

            SysInfo.m_mediatorMain.RaiseRequestActionEvent(this, new RequestActionEventArgs(RequestAction.ReqAction_Close, 0));
        }

        private void DrawVersionString(Graphics g, string szText, Rectangle rtOut)
        {
            DrawSingleLineString(g, szText, FontType.SemiBold, 10, Color.FromArgb(96, 0xFF, 0xFF, 0xFF), rtOut,
                StringAlignment.Near, StringAlignment.Near);
        }

        protected override void OnPaint(PaintEventArgs pea)
        {
            base.OnPaint(pea);

            SuspendLayout();

            Graphics g = pea.Graphics;

            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.TextRenderingHint = TextRenderingHint.AntiAlias;

            Rectangle rtOut = new Rectangle(15, 15, 300, 25);
            DrawVersionString(g, "Version - " + AppVer, rtOut);

            ResumeLayout(true);
        }

        public void ProcRequestAction(object sender, RequestActionEventArgs e)
        {            
            this.SafeCall(() =>
            {
                Log.Write(LogLevel.INFO, "FrmHome::ProcRequestAction", Enum.GetName(typeof(RequestAction), e.Action));

            }, ex => Log.Write(LogLevel.ERROR, "FrmHome::ProcRequestAction()", ex.Message));
        }
    }
}
