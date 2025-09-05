using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace RemoteTest_winform.Forms
{
    public partial class DrawingPanel : Panel
    {
        private bool _drawing = false;
        private Point _lastPoint;
        private List<List<Point>> _lines = new List<List<Point>>();
        private List<Point> _currentLine;

        public DrawingPanel()
        {
            this.DoubleBuffered = true;
            this.BackColor = Color.White;
            this.MouseDown += DrawingPanel_MouseDown;
            this.MouseMove += DrawingPanel_MouseMove;
            this.MouseUp += DrawingPanel_MouseUp;
            this.MouseEnter += (s, e) => { Cursor.Hide(); };
        }

        private void DrawingPanel_MouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                _drawing = true;
                _currentLine = new List<Point> { e.Location };
            }
        }

        private void DrawingPanel_MouseMove(object sender, MouseEventArgs e)
        {
            if (_drawing)
            {
                _currentLine.Add(e.Location);
                Invalidate();
            }
        }

        private void DrawingPanel_MouseUp(object sender, MouseEventArgs e)
        {
            if (_drawing)
            {
                _drawing = false;
                _lines.Add(_currentLine);
                _currentLine = null;
                Invalidate();
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Pen pen = new Pen(Color.Black, (float)1.6);
            base.OnPaint(e);
            var g = e.Graphics;
            foreach (var line in _lines)
            {
                if (line.Count > 1)
                    g.DrawLines(pen, line.ToArray());
            }
            if (_currentLine != null && _currentLine.Count > 1)
                g.DrawLines(pen, _currentLine.ToArray());
        }
    }

    public partial class FrmTouchDrawing : Form
    {
        public FrmTouchDrawing()
        {
            //InitializeComponent();

            DrawingPanel drawingPanel = new DrawingPanel
            {
                Dock = DockStyle.Fill
            };
            this.Controls.Add(drawingPanel);
        }
    }
}
