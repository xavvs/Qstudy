using System.Runtime.InteropServices;
using QStudy_Hub.Models;
using QStudy_Hub.Services;
using QStudy_Hub.Utilities;

namespace QStudy_Hub
{
    public partial class Login : Form
    {
        private readonly AuthenticationService authenticationService = new();
        private readonly AccountService accountService = new();
        private readonly CheckBox rememberUserCheckBox = new() { AutoSize = true, Text = "Remember me", ForeColor = Color.White };

        public Login()
        {
            InitializeComponent();
            BackColor = AuthenticationUi.PageBackground;
            Branding.ApplyLogo(pictureBox1, new Size(128, 112));
            pictureBox1.Location = new Point((ClientSize.Width - pictureBox1.Width) / 2, 28);
            label2.Font = new Font("Segoe UI", 18, FontStyle.Bold);
            label2.ForeColor = AuthenticationUi.Navy;
            label2.Text = "Welcome back";
            label2.Location = new Point((ClientSize.Width - label2.Width) / 2, 150);
            panel1.Location = new Point(58, 204);
            panel4.Location = new Point(58, 228);
            panel2.Location = new Point(58, 254);
            btnlogin.Location = new Point(58, 322);
            btnlogin.Size = new Size(243, 38);
            AuthenticationUi.StylePrimaryButton(btnlogin);
            AuthenticationUi.StyleLinkButton(btnsignin);
            label3.Font = new Font("Segoe UI", 8.5f);
            label3.Location = new Point(83, 382);
            btnsignin.Location = new Point(185, 376);
            btnsignin.Size = new Size(116, 28);
            btnExit.FlatAppearance.MouseOverBackColor = Color.FromArgb(255, 230, 230);
            txtpass.UseSystemPasswordChar = true;
            AcceptButton = btnlogin;
            CancelButton = btnExit;
            txtusername.TabIndex = 0;
            txtpass.TabIndex = 1;
            rememberUserCheckBox.TabIndex = 2;
            btnlogin.TabIndex = 3;
            btnsignin.TabIndex = 4;
            Shown += (_, _) => txtusername.Focus();
            rememberUserCheckBox.ForeColor = AuthenticationUi.Muted;
            rememberUserCheckBox.Location = new Point(panel2.Left, panel2.Bottom + 8);
            Controls.Add(rememberUserCheckBox);
            AuthenticationUi.StyleInput(txtusername, panel4);
            AuthenticationUi.StyleInput(txtpass, panel3);
            MinimumSize = new Size(359, 444);
            Resize += (_, _) => LayoutLogin();
            LayoutLogin();
            Load += Login_Load;
        }

        private void LayoutLogin()
        {
            var left = Math.Max(24, (ClientSize.Width - 243) / 2);
            pictureBox1.Left = (ClientSize.Width - pictureBox1.Width) / 2;
            label2.Left = (ClientSize.Width - label2.Width) / 2;
            panel1.Left = left;
            panel4.Left = left;
            panel2.Left = left;
            btnlogin.Left = left;
            rememberUserCheckBox.Left = left;
            btnsignin.Left = left + 127;
            label3.Left = left + 25;
            btnExit.Left = ClientSize.Width - btnExit.Width - 12;
            panel1.Width = 243;
            panel2.Width = 243;
            panel4.Width = 243;
            btnlogin.Width = 243;
            btnsignin.Width = 116;
            txtusername.Width = 204;
            txtpass.Width = 204;
        }

        private async void Login_Load(object? sender, EventArgs e)
        {
            var tokenPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "QStudyHub", "remember.token");
            if (!File.Exists(tokenPath)) return;
            try
            {
                var profile = await accountService.LoginWithRememberTokenAsync(await File.ReadAllTextAsync(tokenPath));
                if (profile is null) return;
                SessionManager.Start(profile);
                Hide(); using var dashboard = new Dashboard(profile.Username); dashboard.ShowDialog(this); Close();
            }
            catch (Exception) { }
        }

        private async void btnlogin_Click(object sender, EventArgs e)
        {
            var emailOrUsername = txtusername.Text.Trim();
            var password = txtpass.Text;

            if (string.IsNullOrWhiteSpace(emailOrUsername) || string.IsNullOrEmpty(password))
            {
                MessageBox.Show("Enter your email or username and password.", "Login", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                btnlogin.Enabled = false;
                var user = await authenticationService.LoginAsync(emailOrUsername, password);

                if (user is null)
                {
                    MessageBox.Show("Invalid email/username or password.", "Login", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                SessionManager.Start(new UserProfile(user.UserId, user.FullName, user.Username, user.Email, null));
                if (rememberUserCheckBox.Checked && user.UserId != DemoDataStore.DemoUser.UserId)
                {
                    try
                    {
                        var token = await accountService.CreateRememberTokenAsync(user.UserId);
                        var directory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "QStudyHub");
                        Directory.CreateDirectory(directory);
                        await File.WriteAllTextAsync(Path.Combine(directory, "remember.token"), token);
                    }
                    catch (MySqlConnector.MySqlException) { }
                }

                Hide();
                using (var dashboard = new Dashboard(user.Username))
                {
                    dashboard.ShowDialog();
                }
                Close();
            }
            catch (MySqlConnector.MySqlException exception)
            {
                if (string.Equals(emailOrUsername, DemoDataStore.DemoUser.Username, StringComparison.OrdinalIgnoreCase) || string.Equals(emailOrUsername, DemoDataStore.DemoUser.Email, StringComparison.OrdinalIgnoreCase))
                {
                    SessionManager.Start(DemoDataStore.DemoUser);
                    Hide();
                    using var dashboard = new Dashboard(DemoDataStore.DemoUser.Username);
                    dashboard.ShowDialog(this);
                    Close();
                }
                else MessageBox.Show(DatabaseSettings.DescribeConnectionError(exception), "Database connection error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (Exception exception)
            {
                MessageBox.Show(exception.Message, "Login error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                btnlogin.Enabled = true;
            }
        }

        private void btnExit_Click(object sender, EventArgs e) //Exit Button
        {
            SessionManager.End();
            this.Close();
        }

        private void btnsignin_Click(object sender, EventArgs e) //Direct to Signin form
        {
            this.Hide();
            Signin sn = new Signin();
            sn.ShowDialog();
            this.Close();
        }

    }
}
