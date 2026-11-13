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
            txtpass.UseSystemPasswordChar = true;
            rememberUserCheckBox.Location = new Point(panel2.Left, panel2.Bottom + 8);
            Controls.Add(rememberUserCheckBox);
            Load += Login_Load;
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
