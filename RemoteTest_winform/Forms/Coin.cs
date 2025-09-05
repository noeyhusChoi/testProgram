using FMOD;
using RemoteTest_winform.HW;
using System;
using System.Windows.Forms;

namespace RemoteTest_winform.Forms
{
    public partial class Coin : Form
    {
        MH_125 _mh;
        WOOSUNG _ws;

        public Coin()
        {
            InitializeComponent();
            //_mh = new MH_125();
            //_mh.Open("COM4", 9600, parity: System.IO.Ports.Parity.Even);

            _ws = new WOOSUNG("COM4", 9600);

        }

        private void Write_Click(object sender, EventArgs e)
        {
            _ws.GetStatus();

            //Console.WriteLine(_mh.RequestRemainCoins());
        }

        private void Cut_Click(object sender, EventArgs e)
        {
            _ws.RequestReset();
            //Console.WriteLine(_mh.RequestHopperError());

        }

        private void button4_Click(object sender, EventArgs e)
        {
            _ws.RequsetDispense(2);
            //Console.WriteLine(_mh.RequsetHopperReset());

        }

        private void TEST_Click(object sender, EventArgs e)
        {
            //_ws.RequestHopperErrorDispenseCount();
            //_mh.Transaction();
            byte status = 0b_0000_0011;
            bool error = (status & ((1 << 1) | (1 << 3) | (1 << 7))) != 0;
            Console.WriteLine(error);
        }
    }
}
