using System.Windows.Forms;

namespace RemoteTest_winform.Forms
{
    public partial class Form4 : Form
    {
        private readonly Form3 _form3;
        Timer timer = new Timer();
        
        public Form4(Form3 form3)
        {
            _form3 = form3;
            InitializeComponent();
            
            timer.Interval = 500;
            timer.Tick += (sender, args) =>
            {
                button1.Enabled = _form3.isTest;
            };
            timer.Start();
        }
        
        
    }
}