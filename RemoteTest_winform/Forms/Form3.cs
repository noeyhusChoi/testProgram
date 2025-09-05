using System.Windows.Forms;

namespace RemoteTest_winform.Forms
{
    public partial class Form3 : Form
    {
        private Form4 _form4;
        private Timer timer = new Timer();
        public bool isTest;
        
        public Form3()
        {
            InitializeComponent();
            isTest = false;
            
            timer.Interval = 1000;
            timer.Tick += (sender, args) =>
            {
                if(isTest)
                    isTest = false;
                else
                    isTest = true;
            };
            timer.Start();
            
            _form4 = new Form4(this);
            _form4.Show();
        }
        
    }
}