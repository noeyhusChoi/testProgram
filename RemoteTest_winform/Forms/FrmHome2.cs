using DoubleBuffredVideoRender;
using MoneyBoxLib;
using MoneyBoxProject;
using OpenCvSharp;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace RemoteTest_winform.Forms
{
    public partial class FrmHome2 : FrmBase
    {
        public string AppVer = "";

        private string m_szSelectLanguage = "ENG";

        private VideoCapture _videoCapture;
        private Timer _timer;
        Bitmap _frame;
        string _overlayText = "";

        Video video;

        public FrmHome2()
        {
            InitializeComponent();

            this.KeyDown += new KeyEventHandler(FrmHome_KeyDown);

            m_szSelectLanguage = "KOR";

            AppVer = Assembly.GetExecutingAssembly().GetName().Version.ToString();

            m_szSkinBase = System.AppDomain.CurrentDomain.BaseDirectory + "Home";
            m_szSkinInfo = m_szSkinBase + "\\Home_Skin.json";

            LoadSkinInfo(m_szSelectLanguage);

            InitializeComponent();

            CreateActions();


            string videoPath = Path.Combine(
           AppDomain.CurrentDomain.BaseDirectory,
           @"Resources\test4 9：16  With Text 2025-06-26-17-39-23.mp4"
       );

            _videoCapture = new VideoCapture(videoPath);

            //_timer = new Timer();
            //_timer.Interval = (int)(1000.0 / _videoCapture.Fps * 0.85);
            //_timer.Tick += Timer_Tick;
            //_timer.Start();

            video = new Video(videoPath, new Rectangle(0, 0, 1920, 980), this);
            video.Start();

        }

        private void Timer_Tick(object sender, EventArgs e)
        {
            using (var mat = new Mat())
            {
                if (_videoCapture.Read(mat) && !mat.Empty())
                {
                    _frame?.Dispose();
                    _frame = OpenCvSharp.Extensions.BitmapConverter.ToBitmap(mat);

                    // 텍스트 오버레이 예시
                    _overlayText = $"Frame {_videoCapture.PosFrames}";

                    this.Invalidate(); // 다시 그리기(폼 자체)
                }
                else
                {
                    _videoCapture.Set(VideoCaptureProperties.PosFrames, 0); // 루프
                }
            }
        }

        private void FrmHome_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.F5)
            {
                //SysInfo.m_mediatorMain.RaiseShowEnvironmentEvent(this, EventArgs.Empty);
            }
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

            //SysInfo.m_mediatorMain.RaiseRequestActionEvent(this, new RequestActionEventArgs(RequestAction.ReqAction_SelectLanguage_Home, nLang));
        }

        private void OnButtonClickENG(int nIndex)
        {
            //ChangeLanguage((int)SelectLanguasge.LANG_ENG);
        }

        private void OnButtonClickCHS(int nIndex)
        {
            //ChangeLanguage((int)SelectLanguasge.LANG_CHS);
        }

        private void OnButtonClickCHT(int nIndex)
        {
            //ChangeLanguage((int)SelectLanguasge.LANG_CHT);
        }

        private void OnButtonClickJPN(int nIndex)
        {
            //ChangeLanguage((int)SelectLanguasge.LANG_JPN);
        }

        private void OnButtonClickKOR(int nIndex)
        {
            Console.WriteLine("222");
            //ChangeLanguage((int)SelectLanguasge.LANG_KOR);
        }

        private void OnButtonClickClose(int nIndex)
        {
            if (m_bIsClosed)
                return;

            m_bIsClosed = true;

            MoneyBoxLib.SoundControl.SoundCtrl["Click"].Play();

            //SysInfo.m_mediatorMain.RaiseRequestActionEvent(this, new RequestActionEventArgs(RequestAction.ReqAction_Close, 0));
        }

        private void DrawVersionString(Graphics g, string szText, Rectangle rtOut)
        {
            DrawSingleLineString(g, szText, FontType.SemiBold, 10, Color.FromArgb(96, 0xFF, 0xFF, 0xFF), rtOut,
                StringAlignment.Near, StringAlignment.Near);
        }

        protected override void OnPaint(PaintEventArgs pea)
        {
            Graphics g = pea.Graphics;

            //// 1. 영상 프레임
            //if (_frame != null)
            //    g.DrawImage(_frame, new Rectangle(0, 0, 1920, 980));
            if( video._frame_ != null)
                g.DrawImage(video._frame_, new Rectangle(0, 0, 1920, 980));

            base.OnPaint(pea);
            SuspendLayout();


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
                Log.Write(MoneyBoxLib.LogLevel.INFO, "FrmHome::ProcRequestAction", Enum.GetName(typeof(RequestAction), e.Action));

            }, ex => Log.Write(MoneyBoxLib.LogLevel.ERROR, "FrmHome::ProcRequestAction()", ex.Message));
        }
    }

    public enum RequestAction
    {
        ReqAction_Close = 0,
        ReqAction_TimeLimit,

        ReqAction_SelectLanguage_Home,
        ReqAction_SelectLanguage_Maintenance,

        ReqAction_Stop,

        ReqAction_IDCheck1_Prev,
        ReqAction_IDCheck1_Next,

        ReqAction_IDCheck3_Next,

        ReqAction_IDCheck4_TimeLimit,
        ReqAction_IDCheck4_Next,

        ReqAction_IDCheck5_Next,
        ReqAction_IDCheck5_Stop,

        ReqAction_Sell1_Prev,
        ReqAction_Sell1_Next,

        ReqAction_Sell2_Next,

        ReqAction_Buy1_Show,
        ReqAction_Buy1_Prev,
        ReqAction_Buy1_Next,

        ReqAction_Buy2_Next,

        ReqAction_Buy3_Next,

        ReqAction_Result1_ReceiptYes,
        ReqAction_Result1_ReceiptNo,
    };

    public class RequestActionEventArgs : EventArgs
    {
        public RequestAction Action { get; set; }

        public int Param1 { get; set; }
        public int Param2 { get; set; }

        public RequestActionEventArgs(RequestAction reqAction, int nParam1, int nParam2 = 0)
        {
            Action = reqAction;

            Param1 = nParam1;
            Param2 = nParam2;
        }
    }

    public class Mediator
    {
        public delegate void RequestActionEventHandler(object sender, RequestActionEventArgs e);
        public event RequestActionEventHandler RequestActionEvent;

        public void RaiseRequestActionEvent(object sender, RequestActionEventArgs e)
        {
            RequestActionEvent?.Invoke(sender, e);
        }


        public delegate void ResultPrintEventHandler(object sender, bool bValue);
        public event ResultPrintEventHandler ResultPrintEvent;

        public void RaiseResultPrintEvent(object sender, bool bValue)
        {
            ResultPrintEvent?.Invoke(sender, bValue);
        }


        public event EventHandler ScanPrepareEvent;

        public void RaiseScanPrepareEvent(object sender, EventArgs e)
        {
            ScanPrepareEvent?.Invoke(sender, e);
        }


        public event EventHandler ScanReadyEvent;

        public void RaiseScanReadyEvent(object sender, EventArgs e)
        {
            ScanReadyEvent?.Invoke(sender, e);
        }


        public event EventHandler ScanStartEvent;

        public void RaiseScanStartEvent(object sender, EventArgs e)
        {
            ScanStartEvent?.Invoke(sender, e);
        }


        public event EventHandler ScanCloseEvent;

        public void RaiseScanCloseEvent(object sender, EventArgs e)
        {
            ScanCloseEvent?.Invoke(sender, e);
        }


        public event EventHandler ShowEnvironmentEvent;

        public void RaiseShowEnvironmentEvent(object sender, EventArgs e)
        {
            ShowEnvironmentEvent?.Invoke(sender, e);
        }

        public event EventHandler GoBackHomeEvent;

        public void RaiseGoBackHomeEvent(object sender, EventArgs e)
        {
            GoBackHomeEvent?.Invoke(sender, e);
        }

        public delegate void SetMaintenanceEventAdminHandler(object sender, bool bValue);
        public event SetMaintenanceEventAdminHandler SetMaintenanceAdminEvent;

        public void RaiseSetMaintenanceAdminEvent(object sender, bool bValue)
        {
            SetMaintenanceAdminEvent?.Invoke(sender, bValue);
        }

        public delegate void SetMaintenanceEventSystemHandler(object sender, bool bValue);
        public event SetMaintenanceEventSystemHandler SetMaintenanceSystemEvent;

        public void RaiseSetMaintenanceSystemEvent(object sender, bool bValue)
        {
            SetMaintenanceSystemEvent?.Invoke(sender, bValue);
        }

        public event EventHandler CheckUpdateDownloadInfoEvent;

        public void RaiseCheckUpdateDownloadInfoEvent(object sender, EventArgs e)
        {
            CheckUpdateDownloadInfoEvent?.Invoke(sender, e);
        }

        public delegate void RequestUpdateDownloadEventHandler(object sender, bool bValue);
        public event RequestUpdateDownloadEventHandler RequestUpdateDownloadEvent;

        public void RaiseRequestUpdateDownloadEvent(object sender, bool bValue)
        {
            RequestUpdateDownloadEvent?.Invoke(sender, bValue);
        }
    }


}
