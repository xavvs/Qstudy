using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Text;
using System.Windows.Forms;
using QStudy_Hub.Utilities;

namespace QStudy_Hub
{
    public partial class Calendar : Form
    {
        public Calendar()
        {
            InitializeComponent();
            var logo = new PictureBox { Size = new Size(68, 68), Location = new Point(12, 12) };
            Branding.ApplyLogo(logo, logo.Size);
            Controls.Add(logo);
            logo.BringToFront();
        }

        private void Calendar_Load(object sender, EventArgs e)
        {

        }
    }
}
