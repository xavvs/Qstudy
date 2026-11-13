using QStudy_Hub.Services;
using QStudy_Hub.Utilities;

namespace QStudy_Hub.Forms;

public sealed class StudyTimerForm : Form
{
    private readonly StudyTimerService service = new();
    private readonly Label timeLabel = new() { AutoSize = true, Font = new Font("Segoe UI", 32F, FontStyle.Bold), Text = "25:00" };
    private readonly System.Windows.Forms.Timer timer = new() { Interval = 1000 };
    private DateTime endsAt;
    private readonly Button startButton = new() { Text = "Start" };
    private readonly Button stopButton = new() { Text = "Stop" };

    public StudyTimerForm()
    {
        Text = "Pomodoro Study Timer"; Width = 360; Height = 220; StartPosition = FormStartPosition.CenterParent;
        var layout = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, Padding = new Padding(24), WrapContents = false };
        layout.Controls.Add(timeLabel); layout.Controls.Add(startButton); layout.Controls.Add(stopButton); Controls.Add(layout);
        startButton.Click += async (_, _) => await StartAsync(); stopButton.Click += async (_, _) => await StopAsync(); timer.Tick += Timer_Tick; FormClosed += (_, _) => timer.Dispose(); stopButton.Enabled = false;
    }

    private async Task StartAsync()
    {
        try
        {
            await service.StartAsync(SessionManager.RequireUserId());
        }
        catch (MySqlConnector.MySqlException)
        {
        }
        endsAt = DateTime.Now.AddMinutes(25); startButton.Enabled = false; stopButton.Enabled = true; timer.Start();
    }

    private async Task StopAsync()
    {
        timer.Stop();
        var minutes = 25;
        try { minutes = await service.StopAsync(SessionManager.RequireUserId()); }
        catch (MySqlConnector.MySqlException) { }
        timeLabel.Text = $"Saved {minutes} min"; startButton.Enabled = true; stopButton.Enabled = false;
    }

    private void Timer_Tick(object? sender, EventArgs e)
    {
        var remaining = endsAt - DateTime.Now;
        if (remaining <= TimeSpan.Zero) { _ = StopAsync(); return; }
        timeLabel.Text = $"{remaining.Minutes:00}:{remaining.Seconds:00}";
    }
}
