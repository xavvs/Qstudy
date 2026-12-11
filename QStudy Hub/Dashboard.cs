using System.Drawing.Drawing2D;
using QStudy_Hub.Models;
using QStudy_Hub.Repositories;
using QStudy_Hub.Services;
using QStudy_Hub.Utilities;

namespace QStudy_Hub;

public partial class Dashboard : Form
{
    private static readonly Color Navy = Color.FromArgb(27, 42, 74);
    private static readonly Color Blue = Color.FromArgb(37, 99, 235);
    private static readonly Color LightCanvas = Color.FromArgb(244, 247, 254);
    private static readonly Color TextColor = Color.FromArgb(27, 44, 78);
    private static readonly Color Muted = Color.FromArgb(100, 116, 139);
    private readonly Panel contentHost = new();
    private readonly TextBox searchBox = new();
    private readonly List<Button> navButtons = new();
    private readonly Button notificationButton = new();
    private readonly Label accountLabel = new();
    private Panel? sidebar;
    private Panel? drawerShade;
    private Button? themeButton;
    private bool darkMode;
    private DashboardSnapshot snapshot = DemoDataStore.SnapshotForUser(SessionManager.CurrentUser?.UserId ?? DemoDataStore.DemoUser.UserId);
    private readonly DashboardService dashboardService = new();
    private readonly NoteRepository noteRepository = new();
    private readonly ScheduleRepository scheduleRepository = new();
    private readonly StudyTaskRepository studyTaskRepository = new();
    private readonly AssignmentCrudRepository assignmentRepository = new();
    private readonly ReviewerService reviewerService = new();
    private readonly AccountService accountService = new();
    private bool refreshingDashboard;
    private string section = "Dashboard";
    private int UserId => SessionManager.CurrentUser?.UserId ?? DemoDataStore.DemoUser.UserId;
    private UserProfile User => SessionManager.CurrentUser ?? DemoDataStore.DemoUser;
    private Color Canvas => darkMode ? Color.FromArgb(15, 23, 42) : LightCanvas;
    private Color Surface => darkMode ? Color.FromArgb(30, 41, 59) : Color.White;
    private Color Foreground => darkMode ? Color.FromArgb(241, 245, 249) : TextColor;
    private Color Soft => darkMode ? Color.FromArgb(51, 65, 85) : Color.FromArgb(239, 244, 253);

    public Dashboard() : this(DemoDataStore.DemoUser.Username) { }
    public Dashboard(string username)
    {
        InitializeComponent(); darkMode = DemoDataStore.IsDarkMode; KeyPreview = true; KeyDown += DashboardKeyDown; BuildShell(); Load += async (_, _) => await RefreshDashboardAsync(); ShowSection("Dashboard");
    }

    private async Task RefreshDashboardAsync()
    {
        if (refreshingDashboard) return;
        try
        {
            refreshingDashboard = true;
            var liveSnapshot = await dashboardService.LoadAsync(UserId);
            snapshot = IsEmptySnapshot(liveSnapshot) ? DemoDataStore.SnapshotForUser(UserId) : liveSnapshot;
            if (!IsDisposed && section == "Dashboard") ShowSection("Dashboard");
        }
        catch (MySqlConnector.MySqlException exception)
        {
            snapshot = DemoDataStore.SnapshotForUser(UserId);
            if (!IsDisposed && section == "Dashboard") ShowSection("Dashboard");
            Toast($"Live database unavailable: {DatabaseSettings.DescribeConnectionError(exception)}");
        }
        finally { refreshingDashboard = false; }
    }

    private async Task RefreshCurrentSectionAsync()
    {
        snapshot = DemoDataStore.SnapshotForUser(UserId);
        if (section == "Dashboard") ShowSection("Dashboard");
        await RefreshDashboardAsync();
        if (!IsDisposed) ShowSection(section);
    }

    private static bool IsEmptySnapshot(DashboardSnapshot value) =>
        value.Summary.TotalNotes == 0 &&
        value.Summary.TotalReviewers == 0 &&
        value.Summary.TotalAssignments == 0 &&
        value.Summary.TotalTasks == 0 &&
        value.UpcomingSchedule.Count == 0 &&
        value.PlannerTasks.Count == 0 &&
        value.RecentNotes.Count == 0 &&
        value.LatestAssignments.Count == 0;

    private void BuildShell()
    {
        Text = "QStudy Hub"; BackColor = Canvas; MinimumSize = new Size(860, 600); WindowState = FormWindowState.Maximized; FormBorderStyle = FormBorderStyle.None; Controls.Clear();
        sidebar = CreateSidebar(); Controls.Add(sidebar);
        var main = new Panel { Dock = DockStyle.Fill, Tag = "main", BackColor = Canvas, Padding = new Padding(20, 12, 24, 18) };
        main.Controls.Add(contentHost); main.Controls.Add(CreateHeader()); contentHost.Dock = DockStyle.Fill; contentHost.Top = 58; contentHost.Padding = new Padding(0, 10, 0, 0); contentHost.AutoScroll = true; Controls.Add(main); main.BringToFront(); Resize += (_, _) => Responsive(); Responsive();
    }

    private Panel CreateSidebar()
    {
        var panel = new Panel { Dock = DockStyle.Left, Width = 190, BackColor = Navy, Padding = new Padding(15, 20, 15, 15) };
        var flow = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false };
        var logo = new PictureBox { Width = 160, Height = 118, SizeMode = PictureBoxSizeMode.Zoom, BackColor = Color.Transparent, Margin = new Padding(0, 0, 0, 4) };
        Branding.ApplyLogo(logo, new Size(160, 118));
        flow.Controls.Add(logo);
        flow.Controls.Add(new Label { Text = "QStudy Hub", ForeColor = Color.White, Font = new Font("Segoe UI", 15, FontStyle.Bold), TextAlign = ContentAlignment.MiddleCenter, Width = 160, Height = 36, Margin = new Padding(0, 0, 0, 8) });
        flow.Controls.Add(new Label { Text = "", Height = 12, Width = 160 });
        foreach (var item in new[] { ("[D]   Dashboard", "Dashboard"), ("[N]   Notes", "Notes"), ("[S]   Schedules", "Schedules"), ("[T]   Study Planner", "Study Planner"), ("[A]   Assignments", "Assignments"), ("[R]   Reviewers", "Reviewers"), ("", ""), ("[P]   Profile", "Profile"), ("[S]   Settings", "Settings"), ("[L]   Logout", "Logout") })
        {
            if (item.Item2.Length == 0) { flow.Controls.Add(new Label { Text = "", Height = 10, Width = 160 }); continue; }
            var button = new Button { Text = item.Item1, Tag = item.Item2, Width = 160, Height = 42, FlatStyle = FlatStyle.Flat, BackColor = Color.Transparent, ForeColor = Color.White, Font = new Font("Segoe UI", 9), TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(12, 0, 0, 0), Margin = new Padding(0, 2, 0, 2), Cursor = Cursors.Hand };
            button.FlatAppearance.BorderSize = 0; button.Click += (_, _) => { if (item.Item2 == "Logout") Logout(); else { ShowSection(item.Item2); if (ClientSize.Width < 1024) ToggleDrawer(false); } }; navButtons.Add(button); flow.Controls.Add(button);
        }
        panel.Controls.Add(flow); panel.Controls.Add(new Label { Text = "Organize. Study.\nSucceed.", ForeColor = Color.FromArgb(210, 220, 241), Font = new Font("Segoe UI", 9, FontStyle.Italic), Dock = DockStyle.Bottom, Height = 65, TextAlign = ContentAlignment.MiddleCenter }); return panel;
    }

    private Control CreateHeader()
    {
        var header = new Panel { Dock = DockStyle.Top, Height = 52, Tag = "header", BackColor = Canvas };
        searchBox.PlaceholderText = "Search anything...  (Ctrl K)"; searchBox.Font = new Font("Segoe UI", 10); searchBox.Location = new Point(0, 7); searchBox.Size = new Size(410, 36); searchBox.BackColor = Surface; searchBox.ForeColor = Foreground; searchBox.TextChanged += SearchChanged; header.Controls.Add(searchBox);
        var drawer = ActionButton("MENU", () => ToggleDrawer(true)); drawer.Tag = "drawer"; drawer.Size = new Size(64, 36); drawer.Location = new Point(420, 7); drawer.Visible = false; header.Controls.Add(drawer);
        themeButton = ActionButton(darkMode ? "Light" : "Dark", ToggleTheme); themeButton.Size = new Size(64, 36); themeButton.Anchor = AnchorStyles.Top | AnchorStyles.Right; header.Controls.Add(themeButton);
        notificationButton.Text = "Alerts " + DemoDataStore.UnreadNotificationCountForUser(UserId); notificationButton.FlatStyle = FlatStyle.Flat; notificationButton.FlatAppearance.BorderSize = 0; notificationButton.BackColor = Color.Transparent; notificationButton.ForeColor = Foreground; notificationButton.Size = new Size(92, 36); notificationButton.Anchor = AnchorStyles.Top | AnchorStyles.Right; notificationButton.Click += (_, _) => Notifications(notificationButton); header.Controls.Add(notificationButton); 
        accountLabel.Text = $"{User.FullName}  v"; accountLabel.Font = new Font("Segoe UI", 9, FontStyle.Bold); accountLabel.ForeColor = Foreground; accountLabel.TextAlign = ContentAlignment.MiddleCenter; accountLabel.Size = new Size(205, 36); accountLabel.Anchor = AnchorStyles.Top | AnchorStyles.Right; accountLabel.Click += (_, _) => ProfileMenu(accountLabel); header.Controls.Add(accountLabel);
        header.Resize += (_, _) =>
        {
            var compact = header.Width < 1024;
            accountLabel.Visible = header.Width >= 760;
            notificationButton.Visible = header.Width >= 620;
            drawer.Visible = compact;
            searchBox.Width = compact
                ? Math.Max(140, header.Width - (header.Width < 620 ? 84 : 430))
                : 410;
            drawer.Location = new Point(compact ? searchBox.Right + 8 : 420, 7);
            themeButton.Left = header.Width - themeButton.Width - 4;
            notificationButton.Left = accountLabel.Visible
                ? header.Width - 285
                : header.Width - themeButton.Width - notificationButton.Width - 12;
            accountLabel.Left = header.Width - 210;
        }; return header;
        header.Resize += (_, _) => { themeButton.Left = header.Width - 340; notificationButton.Left = header.Width - 285; accountLabel.Left = header.Width - 210; }; return header;
    }

    private Button ActionButton(string text, Action action, bool primary = false)
    {
        var button = new Button { Text = text, AutoSize = true, MinimumSize = new Size(44, 36), Height = 36, BackColor = primary ? Blue : Soft, ForeColor = primary ? Color.White : Foreground, FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand, Margin = new Padding(4), Font = new Font("Segoe UI", 9) };
        button.FlatAppearance.BorderSize = 0; button.MouseEnter += (_, _) => button.BackColor = primary ? Color.FromArgb(29, 78, 216) : darkMode ? Color.FromArgb(71, 85, 105) : Color.FromArgb(219, 234, 254); button.MouseLeave += (_, _) => button.BackColor = primary ? Blue : Soft; button.Click += (_, _) => action(); return button;
    }

    private void Responsive()
    {
        var compact = ClientSize.Width < 1024; if (sidebar is not null) sidebar.Visible = !compact || drawerShade?.Visible == true; var drawer = FindTag(this, "drawer"); if (drawer is not null) drawer.Visible = compact;
        if (compact && drawerShade is null) { drawerShade = new Panel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(110, 0, 0, 0), Visible = false }; drawerShade.Click += (_, _) => ToggleDrawer(false); Controls.Add(drawerShade); drawerShade.BringToFront(); }
    }
    private void ToggleDrawer(bool open) { if (ClientSize.Width >= 1024 || sidebar is null) return; if (drawerShade is null) Responsive(); if (drawerShade is null) return; drawerShade.Visible = open; sidebar.Visible = open; if (open) { drawerShade.BringToFront(); sidebar.BringToFront(); } }
    private static Control? FindTag(Control parent, string tag) { foreach (Control child in parent.Controls) { if (Equals(child.Tag?.ToString(), tag)) return child; var found = FindTag(child, tag); if (found is not null) return found; } return null; }
    private void DashboardKeyDown(object? sender, KeyEventArgs e) { if (e.KeyCode == Keys.Escape) { if (drawerShade?.Visible == true) ToggleDrawer(false); else Close(); } else if ((e.Control && e.KeyCode == Keys.K) || (e.KeyCode == Keys.Oem2 && ActiveControl is not TextBox)) { e.SuppressKeyPress = true; searchBox.Focus(); searchBox.SelectAll(); } }

    private void ShowSection(string name)
    {
        snapshot = DemoDataStore.SnapshotForUser(UserId);
        section = name; foreach (var button in navButtons) button.BackColor = Equals(button.Tag, name) ? Blue : Color.Transparent; contentHost.Controls.Clear(); var view = name switch { "Dashboard" => DashboardView(), "Notes" => NotesView(), "Schedules" => ScheduleView(), "Study Planner" => PlannerView(), "Assignments" => AssignmentView(), "Reviewers" => ReviewerView(), "Profile" => ProfileView(), "Settings" => SettingsView(), _ => DashboardView() }; view.Dock = DockStyle.Fill; contentHost.Controls.Add(view);
    }
    private Panel Page(string title)
    {
        const int headerHeight = 54;
        var page = new Panel { BackColor = Canvas, AutoScroll = true, Padding = new Padding(0, headerHeight + 4, 12, 12) };
        var titleLabel = new Label { Text = title, Location = new Point(0, 0), Size = new Size(800, 44), Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right, ForeColor = Foreground, Font = new Font("Segoe UI", 19, FontStyle.Bold) };
        page.Controls.Add(titleLabel);
        var dockModes = new Dictionary<Control, DockStyle>();
        var layingOut = false;
        void LayoutPage()
        {
            if (layingOut) return; layingOut = true;
            try
            {
                var width = Math.Max(0, page.ClientSize.Width - page.Padding.Left - page.Padding.Right); var top = headerHeight + 4; var bottom = Math.Max(top, page.ClientSize.Height - page.Padding.Bottom);
                titleLabel.Bounds = new Rectangle(0, 0, width, headerHeight - 4);
                foreach (var control in page.Controls.Cast<Control>().Where(control => control != titleLabel && dockModes.GetValueOrDefault(control) == DockStyle.Top)) { control.Bounds = new Rectangle(0, top, width, control.Height); top += control.Height; }
                foreach (var control in page.Controls.Cast<Control>().Where(control => control != titleLabel && dockModes.GetValueOrDefault(control) == DockStyle.Fill)) control.Bounds = new Rectangle(0, top, width, Math.Max(0, bottom - top));
                foreach (var control in page.Controls.Cast<Control>().Where(control => control != titleLabel && dockModes.GetValueOrDefault(control) == DockStyle.None && control.Location == Point.Empty)) control.Location = new Point(0, top);
            }
            finally { layingOut = false; }
        }
        page.ControlAdded += (_, args) => { if (args.Control == titleLabel) return; dockModes[args.Control] = args.Control.Dock; args.Control.Dock = DockStyle.None; LayoutPage(); };
        page.Resize += (_, _) => LayoutPage();
        page.Layout += (_, _) => LayoutPage();
        return page;
    }
    private Panel Card(string title)
    {
        var card = new Panel { BackColor = Surface, Padding = new Padding(18, 52, 18, 18), Margin = new Padding(0, 0, 18, 18) };
        card.Paint += (_, e) => { using var path = RoundPath(card.ClientRectangle, 16); using var fill = new SolidBrush(Surface); using var pen = new Pen(darkMode ? Color.FromArgb(71, 85, 105) : Color.FromArgb(226, 232, 240)); e.Graphics.SmoothingMode = SmoothingMode.AntiAlias; e.Graphics.FillPath(fill, path); e.Graphics.DrawPath(pen, path); };
        card.Controls.Add(new Label { Text = title, AutoSize = false, Location = new Point(18, 16), Size = new Size(420, 28), ForeColor = Foreground, Font = new Font("Segoe UI", 10, FontStyle.Bold), BackColor = Color.Transparent });
        return card;
    }
    private static GraphicsPath RoundPath(Rectangle r, int radius) { var p = new GraphicsPath(); var d = radius * 2; p.AddArc(r.X, r.Y, d, d, 180, 90); p.AddArc(r.Right - d, r.Y, d, d, 270, 90); p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); p.AddArc(r.X, r.Bottom - d, d, d, 90, 90); p.CloseFigure(); return p; }

    private Control DashboardView()
    {
        var page = Page("Dashboard"); var flow = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true, Padding = new Padding(0, 8, 8, 12) }; var summary = snapshot.Summary;
        var hero = new Panel { Height = 105, BackColor = Blue, Padding = new Padding(22, 14, 22, 12), Margin = new Padding(0, 0, 0, 16) }; hero.Controls.Add(new Label { Text = $"{Greeting()}, {User.Username}!", ForeColor = Color.White, BackColor = Color.Transparent, Font = new Font("Segoe UI", 21, FontStyle.Bold), Dock = DockStyle.Top, Height = 42 }); hero.Controls.Add(new Label { Text = "Keep going! You're doing great this semester.", ForeColor = Color.White, BackColor = Color.Transparent, Font = new Font("Segoe UI", 10.5f), Dock = DockStyle.Top, Height = 26 }); flow.Controls.Add(hero);
        var metrics = new TableLayoutPanel { Height = 128, ColumnCount = 4, Margin = new Padding(0, 0, 0, 16), Padding = new Padding(0, 0, 0, 2) }; for (var i = 0; i < 4; i++) metrics.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25)); Metric(metrics, 0, "Assignments", "Assignments Completed", $"{summary.CompletedAssignments} / {summary.TotalAssignments}"); Metric(metrics, 1, "Goals", "Study Goals Finished", $"{summary.CompletedTasks} / {summary.TotalTasks}"); Metric(metrics, 2, "Review", "Review Materials Read", $"{summary.CompletedReviewers} / {summary.TotalReviewers}"); Metric(metrics, 3, "Weekly", "Weekly Productivity", $"{summary.ProductivityScore:0.##}%"); flow.Controls.Add(metrics);
        var grid = new TableLayoutPanel { Height = 320, ColumnCount = 3, Margin = new Padding(0, 0, 0, 16) }; for (var i = 0; i < 3; i++) grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33f)); var scheduleCard = ScheduleCard(); var plannerCard = PlannerCard(); var progressCard = ProgressCard(); scheduleCard.Dock = DockStyle.Fill; plannerCard.Dock = DockStyle.Fill; progressCard.Dock = DockStyle.Fill; grid.Controls.Add(scheduleCard, 0, 0); grid.Controls.Add(plannerCard, 1, 0); grid.Controls.Add(progressCard, 2, 0); flow.Controls.Add(grid);
        var bottom = new TableLayoutPanel { Height = 270, ColumnCount = 3, Margin = new Padding(0, 0, 0, 16) }; for (var i = 0; i < 3; i++) bottom.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33f)); var notesCard = NotesCard(); var assignmentsCard = AssignmentsCard(); var quickActions = QuickActions(); notesCard.Dock = DockStyle.Fill; assignmentsCard.Dock = DockStyle.Fill; quickActions.Dock = DockStyle.Fill; bottom.Controls.Add(notesCard, 0, 0); bottom.Controls.Add(assignmentsCard, 1, 0); bottom.Controls.Add(quickActions, 2, 0); flow.Controls.Add(bottom);
        void ResizeDashboardRows()
        {
            var width = Math.Max(0, page.ClientSize.Width - 35);
            hero.Width = width; metrics.Width = width; grid.Width = width; bottom.Width = width;

            var metricColumns = width >= 900 ? 4 : width >= 500 ? 2 : 1;
            metrics.SuspendLayout();
            metrics.ColumnCount = metricColumns;
            metrics.RowCount = (int)Math.Ceiling(4d / metricColumns);
            metrics.ColumnStyles.Clear();
            metrics.RowStyles.Clear();
            for (var i = 0; i < metricColumns; i++) metrics.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / metricColumns));
            for (var i = 0; i < metrics.RowCount; i++) metrics.RowStyles.Add(new RowStyle(SizeType.Percent, 100f / metrics.RowCount));
            for (var i = 0; i < metrics.Controls.Count; i++) metrics.SetCellPosition(metrics.Controls[i], new TableLayoutPanelCellPosition(i % metricColumns, i / metricColumns));
            metrics.Height = metricColumns == 4 ? 128 : metricColumns == 2 ? 260 : 512;
            metrics.ResumeLayout(true);

            ResizeCardGrid(grid, width, grid.Controls.Cast<Control>().ToArray(), 320);
            ResizeCardGrid(bottom, width, bottom.Controls.Cast<Control>().ToArray(), 270);

            var gridHeight = grid.ColumnCount == 1 ? 960 : grid.ColumnCount == 2 ? 640 : 320;
            var bottomHeight = bottom.ColumnCount == 1 ? 810 : bottom.ColumnCount == 2 ? 540 : 270;
            grid.Height = gridHeight;
            bottom.Height = bottomHeight;
        }

        void ResizeCardGrid(TableLayoutPanel panel, int width, Control[] cards, int cardHeight)
        {
            var columns = width >= 1050 ? 3 : width >= 620 ? 2 : 1;
            panel.SuspendLayout();
            panel.ColumnCount = columns;
            panel.RowCount = (int)Math.Ceiling(cards.Length / (double)columns);
            panel.ColumnStyles.Clear();
            panel.RowStyles.Clear();
            for (var i = 0; i < columns; i++) panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / columns));
            for (var i = 0; i < panel.RowCount; i++) panel.RowStyles.Add(new RowStyle(SizeType.Absolute, cardHeight));
            foreach (var card in cards) panel.Controls.Remove(card);
            for (var i = 0; i < cards.Length; i++) panel.Controls.Add(cards[i], i % columns, i / columns);
            panel.ResumeLayout(true);
        }
        page.Resize += (_, _) => ResizeDashboardRows(); page.Controls.Add(flow); ResizeDashboardRows(); return page;
    }
    private void Metric(TableLayoutPanel parent, int column, string icon, string title, string value)
    {
        var card = Card(title); card.Dock = DockStyle.Fill; card.Margin = new Padding(5, 0, 5, 0); card.Padding = new Padding(12, 10, 12, 10);
        var heading = card.Controls.OfType<Label>().First(); card.Controls.Remove(heading); heading.Dock = DockStyle.Fill; heading.Font = new Font("Segoe UI", 9, FontStyle.Bold); heading.TextAlign = ContentAlignment.MiddleCenter;
        var amount = new Label { Text = $"{icon}  {value}", ForeColor = Foreground, Font = new Font("Segoe UI", 13, FontStyle.Bold), Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter, AutoEllipsis = false };
        var content = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = Color.Transparent }; content.RowStyles.Add(new RowStyle(SizeType.Percent, 50)); content.RowStyles.Add(new RowStyle(SizeType.Percent, 50)); content.Controls.Add(heading, 0, 0); content.Controls.Add(amount, 0, 1); card.Controls.Add(content); parent.Controls.Add(card, column, 0);
    }
    private Panel ScheduleCard() { var card = Card("  Upcoming Schedule"); var list = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true }; foreach (var item in snapshot.UpcomingSchedule.Take(3)) { var value = item; var row = ActionButton($"{item.StartsAt:ddd, MMM d}    {item.Title}\n{item.StartsAt:h:mm tt}  {item.EndsAt:h:mm tt}", () => EditSchedule(value)); row.Width = 280; list.Controls.Add(row); } var view = ActionButton("View All ", () => ShowSection("Schedules")); view.Dock = DockStyle.Bottom; card.Controls.Add(list); card.Controls.Add(view); return card; }
    private Panel PlannerCard() { var card = Card("  My Study Planner"); var list = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true }; foreach (var item in snapshot.PlannerTasks.Take(4)) { var task = item; var check = new CheckBox { Text = task.TaskName, Checked = task.Status == "Completed", AutoSize = true, Height = 34, MinimumSize = new Size(44, 34), ForeColor = Foreground }; check.CheckedChanged += (_, _) => { DemoDataStore.SetTaskCompleted(UserId, task.PlannerId, check.Checked); Toast("Study goal updated"); }; list.Controls.Add(check); } var quick = new TextBox { PlaceholderText = "+ Add quick task...", Width = 250, Height = 32 }; quick.KeyDown += (_, e) => { if (e.KeyCode == Keys.Enter && !string.IsNullOrWhiteSpace(quick.Text)) { DemoDataStore.SaveTask(new PlannerTask(0, UserId, quick.Text.Trim(), null, DateTime.Today.AddDays(3), "Medium", "Pending", DateTime.UtcNow)); quick.Clear(); Toast("Task added"); ShowSection("Dashboard"); } }; list.Controls.Add(quick); var view = ActionButton("View All ", () => ShowSection("Study Planner")); view.Dock = DockStyle.Bottom; card.Controls.Add(list); card.Controls.Add(view); return card; }
    private Panel ProgressCard() { var card = Card("Progress Overview"); var list = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false }; var s = snapshot.Summary; Progress(list, "Assignments", Percentage(s.CompletedAssignments, s.TotalAssignments)); Progress(list, "Study Goals", Percentage(s.CompletedTasks, s.TotalTasks)); Progress(list, "Notes Completion", Percentage(s.CompletedNotes, s.TotalNotes)); Progress(list, "Weekly Productivity", (int)Math.Round(s.ProductivityScore)); card.Controls.Add(list); return card; }
    private static int Percentage(int completed, int total) => total == 0 ? 0 : Math.Clamp((int)Math.Round(completed * 100d / total), 0, 100);
    private void Progress(Control parent, string title, int value) { parent.Controls.Add(new Label { Text = $"{title}   {value}%", ForeColor = Foreground, Width = 270, Height = 22 }); parent.Controls.Add(new ProgressBar { Value = Math.Clamp(value, 0, 100), Maximum = 100, Width = 270, Height = 10, Style = ProgressBarStyle.Continuous }); }
    private Panel NotesCard() { var card = Card("  Recent Notes"); var list = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true, Padding = new Padding(0, 0, 0, 4) }; foreach (var item in snapshot.RecentNotes) { var note = item; var preview = new Button { Text = $"{note.Title}\n{note.Subject}    {note.UpdatedAt.ToLocalTime():MMM d}\n{Preview(note.Content, 92)}", Width = 310, Height = 68, TextAlign = ContentAlignment.TopLeft, Padding = new Padding(10, 7, 10, 5), BackColor = Soft, ForeColor = Foreground, FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand, Font = new Font("Segoe UI", 9) }; preview.FlatAppearance.BorderSize = 0; preview.Click += (_, _) => EditNote(note); list.Controls.Add(preview); } if (list.Controls.Count == 0) list.Controls.Add(new Label { Text = "No notes yet. Create your first note.", ForeColor = Muted, AutoSize = true, Padding = new Padding(4, 8, 0, 0) }); var view = ActionButton("View All ", () => ShowSection("Notes")); view.Dock = DockStyle.Bottom; card.Controls.Add(list); card.Controls.Add(view); return card; }
    private Panel AssignmentsCard() { var card = Card("  Latest Assignments"); var list = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false }; foreach (var item in snapshot.LatestAssignments) { var assignment = item; var row = new FlowLayoutPanel { Width = 310, Height = 42 }; row.Controls.Add(ActionButton(assignment.Title, () => EditAssignment(assignment))); var status = ActionButton(assignment.Status, () => CycleStatus(assignment), true); new ToolTip().SetToolTip(status, "Click to update status"); row.Controls.Add(status); list.Controls.Add(row); } var view = ActionButton("View All ", () => ShowSection("Assignments")); view.Dock = DockStyle.Bottom; card.Controls.Add(list); card.Controls.Add(view); return card; }
    private Panel QuickActions() { var card = Card("  Quick Actions"); var list = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false }; list.Controls.Add(ActionButton("  Create Note", () => EditNote(null), true)); list.Controls.Add(ActionButton("  Add Schedule", () => EditSchedule(null), true)); list.Controls.Add(ActionButton("  Add Task", () => EditTask(null), true)); list.Controls.Add(ActionButton("  Upload Reviewer", () => EditReviewer(null), true)); card.Controls.Add(list); return card; }

    private Control NotesView()
    {
        var page = Page("Notes"); var bar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 52 }; var search = new TextBox { PlaceholderText = "Search notes...", Width = 220 }; var filter = new ComboBox { Width = 130, DropDownStyle = ComboBoxStyle.DropDownList }; filter.Items.AddRange(new object[] { "All subjects", "Python", "Math", "Science" }); filter.SelectedIndex = 0; bar.Controls.Add(search); bar.Controls.Add(filter); bar.Controls.Add(ActionButton("+ New Note", () => EditNote(null), true)); page.Controls.Add(bar); var list = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true, Padding = new Padding(0, 8, 0, 12) }; void Reload() { list.Controls.Clear(); var subject = filter.SelectedIndex == 0 ? null : filter.Text; var notes = DemoDataStore.ListNotes(UserId, search.Text, subject).ToArray(); if (notes.Length == 0) list.Controls.Add(Empty("No notes match this filter.", () => EditNote(null), "Create your first note")); foreach (var item in notes) { var note = item; var row = new FlowLayoutPanel { Width = 950, Height = 96, WrapContents = false, Padding = new Padding(0, 4, 0, 4) }; var preview = new Panel { Width = 570, Height = 86, BackColor = Soft, Padding = new Padding(12, 8, 12, 6), Cursor = Cursors.Hand }; preview.Controls.Add(new Label { Text = $"{(note.IsPinned ? "* " : string.Empty)}{note.Title}", ForeColor = Foreground, Font = new Font("Segoe UI", 10, FontStyle.Bold), Dock = DockStyle.Top, Height = 24 }); preview.Controls.Add(new Label { Text = $"{note.Subject} - {note.UpdatedAt.ToLocalTime():MMM d, yyyy}", ForeColor = Muted, Dock = DockStyle.Top, Height = 20 }); preview.Controls.Add(new Label { Text = Preview(note.Content, 110), ForeColor = Foreground, Dock = DockStyle.Fill, AutoEllipsis = true }); preview.Click += (_, _) => EditNote(note); foreach (Control child in preview.Controls) child.Click += (_, _) => EditNote(note); row.Controls.Add(preview); row.Controls.Add(ActionButton("View/Edit", () => EditNote(note))); row.Controls.Add(ActionButton("Duplicate", () => { DemoDataStore.SaveNote(note with { NoteId = 0, Title = note.Title + " (Copy)" }); Toast("Note duplicated"); Reload(); })); row.Controls.Add(ActionButton("Delete", () => DeleteNote(note, Reload))); list.Controls.Add(row); } } search.TextChanged += (_, _) => Reload(); filter.SelectedIndexChanged += (_, _) => Reload(); page.Controls.Add(list); Reload(); return page;
    }

    private Control ScheduleView()
    {
        var page = Page("Schedules");
        var toolbar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 52, FlowDirection = FlowDirection.LeftToRight, WrapContents = false };
        toolbar.Controls.Add(new Label { Text = "Your upcoming schedule", ForeColor = Muted, AutoSize = true, Padding = new Padding(4, 10, 18, 0) });
        toolbar.Controls.Add(ActionButton("+ Add Schedule", () => EditSchedule(null), true)); page.Controls.Add(toolbar);
        var list = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true, Padding = new Padding(0, 4, 12, 18) };
        var schedule = DemoDataStore.ListSchedules(UserId).OrderBy(item => item.StartsAt).ToArray();
        if (schedule.Length == 0) list.Controls.Add(Empty("Your schedule is clear.", () => EditSchedule(null), "Add a schedule"));
        foreach (var group in schedule.GroupBy(item => item.StartsAt.Date))
        {
            var events = group.OrderBy(item => item.StartsAt).ToArray();
            var day = new Panel { Width = 950, Height = 58 + events.Length * 58, BackColor = Surface, Margin = new Padding(0, 0, 0, 12) };
            var date = group.Key; var heading = new Label { Text = $"{date:dddd, MMMM d, yyyy}{(date == DateTime.Today ? "    TODAY" : string.Empty)}", ForeColor = Foreground, Font = new Font("Segoe UI", 11, FontStyle.Bold) };
            var eventList = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = false };
            foreach (var item in events)
            {
                var value = item; var row = new FlowLayoutPanel { Width = 900, Height = 52, WrapContents = false, BackColor = Soft, Margin = new Padding(0, 2, 0, 4), Padding = new Padding(8, 4, 4, 4) };
                row.Controls.Add(new Label { Text = $"{item.StartsAt:h:mm tt}\n{item.EndsAt:h:mm tt}", ForeColor = Blue, Font = new Font("Segoe UI", 9, FontStyle.Bold), TextAlign = ContentAlignment.MiddleCenter, Width = 105, Height = 42 });
                row.Controls.Add(new Label { Text = $"{item.Title}\n{item.Subject ?? "No subject"}{(string.IsNullOrWhiteSpace(item.Location) ? string.Empty : $"    {item.Location}")}", ForeColor = Foreground, Font = new Font("Segoe UI", 9), Width = 620, Height = 42, Padding = new Padding(8, 3, 0, 0) });
                row.Controls.Add(ActionButton("Edit", () => EditSchedule(value))); row.Controls.Add(ActionButton("Delete", async () => { if (Confirm("Delete this schedule?")) { DemoDataStore.DeleteSchedule(UserId, value.ScheduleId); Toast("Schedule deleted"); await RefreshCurrentSectionAsync(); } })); eventList.Controls.Add(row);
            }
            heading.Bounds = new Rectangle(14, 10, day.Width - 28, 30); eventList.Bounds = new Rectangle(14, 44, day.Width - 28, day.Height - 54); day.Controls.Add(eventList); day.Controls.Add(heading); heading.BringToFront(); list.Controls.Add(day);
        }
        page.Controls.Add(list); return page;
    }
    private Control PlannerView()
    {
        var page = Page("Study Planner");
        var toolbar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 58, WrapContents = false };
        var tasks = DemoDataStore.ListTasks(UserId); var completed = tasks.Count(item => item.Status.Equals("Completed", StringComparison.OrdinalIgnoreCase));
        toolbar.Controls.Add(new Label { Text = $"{completed} of {tasks.Count} tasks completed    Plan your week with focus", ForeColor = Muted, AutoSize = true, Padding = new Padding(4, 10, 20, 0) }); toolbar.Controls.Add(ActionButton("+ Add Task", () => EditTask(null), true)); page.Controls.Add(toolbar);
        var board = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1, Padding = new Padding(0, 4, 12, 14) }; board.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); for (var i = 0; i < 3; i++) board.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33f));
        AddColumn(0, "To do", "Pending", Color.FromArgb(100, 116, 139)); AddColumn(1, "In progress", "In Progress", Color.FromArgb(37, 99, 235)); AddColumn(2, "Completed", "Completed", Color.FromArgb(22, 163, 74)); page.Controls.Add(board); return page;

    private Control ScheduleView()
    {
        var page = Page("Schedules");
        var toolbar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 52, FlowDirection = FlowDirection.LeftToRight, WrapContents = false };
        toolbar.Controls.Add(new Label { Text = "Your upcoming schedule", ForeColor = Muted, AutoSize = true, Padding = new Padding(4, 10, 18, 0) });
        toolbar.Controls.Add(ActionButton("+ Add Schedule", () => EditSchedule(null), true)); page.Controls.Add(toolbar);
        var list = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true, Padding = new Padding(0, 4, 12, 18) };
        var schedule = DemoDataStore.ListSchedules(UserId).OrderBy(item => item.StartsAt).ToArray();
        if (schedule.Length == 0) list.Controls.Add(Empty("Your schedule is clear.", () => EditSchedule(null), "Add a schedule"));
        foreach (var group in schedule.GroupBy(item => item.StartsAt.Date))
        {
            var events = group.OrderBy(item => item.StartsAt).ToArray();
            var day = new Panel { Width = 950, Height = 58 + events.Length * 58, BackColor = Surface, Margin = new Padding(0, 0, 0, 12) };
            var date = group.Key; var heading = new Label { Text = $"{date:dddd, MMMM d, yyyy}{(date == DateTime.Today ? "    TODAY" : string.Empty)}", ForeColor = Foreground, Font = new Font("Segoe UI", 11, FontStyle.Bold) };
            var eventList = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = false };
            foreach (var item in events)
            {
                var value = item; var row = new FlowLayoutPanel { Width = 900, Height = 52, WrapContents = false, BackColor = Soft, Margin = new Padding(0, 2, 0, 4), Padding = new Padding(8, 4, 4, 4) };
                row.Controls.Add(new Label { Text = $"{item.StartsAt:h:mm tt}\n{item.EndsAt:h:mm tt}", ForeColor = Blue, Font = new Font("Segoe UI", 9, FontStyle.Bold), TextAlign = ContentAlignment.MiddleCenter, Width = 105, Height = 42 });
                row.Controls.Add(new Label { Text = $"{item.Title}\n{item.Subject ?? "No subject"}{(string.IsNullOrWhiteSpace(item.Location) ? string.Empty : $"    {item.Location}")}", ForeColor = Foreground, Font = new Font("Segoe UI", 9), Width = 620, Height = 42, Padding = new Padding(8, 3, 0, 0) });
                row.Controls.Add(ActionButton("Edit", () => EditSchedule(value))); row.Controls.Add(ActionButton("Delete", async () => { if (Confirm("Delete this schedule?")) { DemoDataStore.DeleteSchedule(UserId, value.ScheduleId); Toast("Schedule deleted"); await RefreshCurrentSectionAsync(); } })); eventList.Controls.Add(row);
            }
            heading.Bounds = new Rectangle(14, 10, day.Width - 28, 30); eventList.Bounds = new Rectangle(14, 44, day.Width - 28, day.Height - 54); day.Controls.Add(eventList); day.Controls.Add(heading); heading.BringToFront(); list.Controls.Add(day);
        }
        page.Controls.Add(list); return page;
    }
    private Control PlannerView()
    {
        var page = Page("Study Planner");
        var toolbar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 58, WrapContents = false };
        var tasks = DemoDataStore.ListTasks(UserId); var completed = tasks.Count(item => item.Status.Equals("Completed", StringComparison.OrdinalIgnoreCase));
        toolbar.Controls.Add(new Label { Text = $"{completed} of {tasks.Count} tasks completed    Plan your week with focus", ForeColor = Muted, AutoSize = true, Padding = new Padding(4, 10, 20, 0) }); toolbar.Controls.Add(ActionButton("+ Add Task", () => EditTask(null), true)); page.Controls.Add(toolbar);
        var board = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1, Padding = new Padding(0, 4, 12, 14) }; board.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); for (var i = 0; i < 3; i++) board.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33f));
        AddColumn(0, "To do", "Pending", Color.FromArgb(100, 116, 139)); AddColumn(1, "In progress", "In Progress", Color.FromArgb(37, 99, 235)); AddColumn(2, "Completed", "Completed", Color.FromArgb(22, 163, 74)); page.Controls.Add(board); return page;

        void AddColumn(int index, string title, string status, Color accent)
        {
            var column = new Panel { Dock = DockStyle.Fill, BackColor = Soft, Margin = new Padding(0, 0, 10, 0) };
            var heading = new Panel { BackColor = accent, Padding = new Padding(10, 0, 10, 0) }; heading.Controls.Add(new Label { Text = $"{title.ToUpperInvariant()}    {tasks.Count(item => item.Status.Equals(status, StringComparison.OrdinalIgnoreCase))}", Dock = DockStyle.Fill, ForeColor = Color.White, Font = new Font("Segoe UI", 9, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft });
            var items = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true, Padding = new Padding(0, 8, 0, 0) };
            var matching = tasks.Where(item => item.Status.Equals(status, StringComparison.OrdinalIgnoreCase)).OrderBy(item => item.DueDate).ToArray();
            if (matching.Length == 0) items.Controls.Add(new Label { Text = status == "Completed" ? "Completed tasks appear here." : "No tasks here yet.", ForeColor = Muted, AutoSize = true, Padding = new Padding(4, 8, 0, 0) });
            foreach (var item in matching)
            {
                var value = item; var taskCard = new Panel { Width = 285, Height = 154, BackColor = Surface, Margin = new Padding(0, 0, 0, 10), Padding = new Padding(10) };
                var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4 }; layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 28)); layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 22)); layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
                layout.Controls.Add(new Label { Text = item.TaskName, ForeColor = Foreground, Font = new Font("Segoe UI", 10, FontStyle.Bold), Dock = DockStyle.Fill, AutoEllipsis = true }, 0, 0);
                layout.Controls.Add(new Label { Text = $"{item.Priority} priority    Due {item.DueDate:MMM d}", ForeColor = accent, Font = new Font("Segoe UI", 8.5f), Dock = DockStyle.Fill }, 0, 1);
                layout.Controls.Add(new Label { Text = string.IsNullOrWhiteSpace(item.Description) ? "No description added." : item.Description, ForeColor = Muted, Dock = DockStyle.Fill, AutoEllipsis = true }, 0, 2);
                var actions = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft, WrapContents = true, Padding = new Padding(0, 2, 0, 2), AutoScroll = false }; actions.Controls.Add(ActionButton("Edit", () => EditTask(value))); actions.Controls.Add(ActionButton("Delete", async () => { if (Confirm("Delete this task?")) { DemoDataStore.DeleteTask(UserId, value.PlannerId); await RefreshCurrentSectionAsync(); } })); actions.Controls.Add(ActionButton(StatusLabel(value.Status), () => CycleTaskStatus(value), true)); layout.Controls.Add(actions, 0, 3); taskCard.Controls.Add(layout); items.Controls.Add(taskCard);
            }
            column.Controls.Add(items); column.Controls.Add(heading); void ResizeColumn() { var width = Math.Max(100, column.ClientSize.Width - 24); heading.Bounds = new Rectangle(12, 12, width, 38); items.Bounds = new Rectangle(12, 58, width, Math.Max(40, column.ClientSize.Height - 70)); } column.Resize += (_, _) => ResizeColumn(); ResizeColumn(); heading.BringToFront(); board.Controls.Add(column, index, 0);
        }
    }

    private sealed class TaskEditor : Form
    {
        private readonly TextBox taskNameInput = new();
        private readonly TextBox descriptionInput = new();
        private readonly DateTimePicker dueDateInput = new();
        private readonly ComboBox priorityInput = new();
        private readonly ComboBox statusInput = new();

        public string TaskNameValue => taskNameInput.Text.Trim();
        public string DescriptionValue => descriptionInput.Text.Trim();
        public DateTime DueDateValue => dueDateInput.Value.Date;
        public string PriorityValue => priorityInput.Text;
        public string StatusValue => statusInput.Text;

        public TaskEditor(PlannerTask? item)
        {
            Text = item is null ? "Add study task" : "Edit study task";
            Width = 560; Height = 430; StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = false; MinimizeBox = false;
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 6, Padding = new Padding(24) };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 115)); layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            for (var i = 0; i < 4; i++) layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
            taskNameInput.Text = item?.TaskName ?? "New study task";
            descriptionInput.Text = item?.Description ?? string.Empty; descriptionInput.Multiline = true; descriptionInput.Dock = DockStyle.Fill;
            dueDateInput.Value = item?.DueDate ?? DateTime.Today.AddDays(3);
            priorityInput.Items.AddRange(new object[] { "Low", "Medium", "High" }); priorityInput.SelectedItem = item?.Priority ?? "Medium";
            statusInput.Items.AddRange(new object[] { "Pending", "In Progress", "Completed" }); statusInput.SelectedItem = item?.Status ?? "Pending";
            AddField(layout, "Task", taskNameInput, 0); AddField(layout, "Due date", dueDateInput, 1); AddField(layout, "Priority", priorityInput, 2); AddField(layout, "Status", statusInput, 3);
            layout.Controls.Add(new Label { Text = "Description", AutoSize = true, Anchor = AnchorStyles.Left, ForeColor = TextColor }, 0, 4); layout.Controls.Add(descriptionInput, 1, 4);
            var save = new Button { Text = "Save task", Width = 110, Height = 34, BackColor = Blue, ForeColor = Color.White, FlatStyle = FlatStyle.Flat, DialogResult = DialogResult.OK }; save.FlatAppearance.BorderSize = 0;
            var cancel = new Button { Text = "Cancel", Width = 90, Height = 34, DialogResult = DialogResult.Cancel }; var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft }; buttons.Controls.Add(save); buttons.Controls.Add(cancel); layout.Controls.Add(buttons, 1, 5);
            Controls.Add(layout); AcceptButton = save; CancelButton = cancel;
        }

        private static void AddField(TableLayoutPanel layout, string label, Control input, int row) { layout.Controls.Add(new Label { Text = label, AutoSize = true, Anchor = AnchorStyles.Left, ForeColor = TextColor }, 0, row); input.Dock = DockStyle.Fill; layout.Controls.Add(input, 1, row); }
    }
    private Control AssignmentView()
    {
        var page = Page("Assignments"); var toolbar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 58, WrapContents = false }; var assignments = DemoDataStore.ListAssignments(UserId); var completed = assignments.Count(item => item.Status.Equals("Completed", StringComparison.OrdinalIgnoreCase));
        toolbar.Controls.Add(new Label { Text = $"{completed} of {assignments.Count} assignments completed", ForeColor = Muted, AutoSize = true, Padding = new Padding(4, 10, 20, 0) }); toolbar.Controls.Add(ActionButton("+ New Assignment", () => EditAssignment(null), true)); page.Controls.Add(toolbar);
        var board = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1, Padding = new Padding(0, 4, 12, 14) }; for (var i = 0; i < 3; i++) board.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33f));
        AddColumn(0, "Pending", Color.FromArgb(100, 116, 139)); AddColumn(1, "In Progress", Color.FromArgb(37, 99, 235)); AddColumn(2, "Completed", Color.FromArgb(22, 163, 74)); page.Controls.Add(board); return page;

        void AddColumn(int index, string status, Color accent)
        {
            var column = new Panel { Dock = DockStyle.Fill, BackColor = Soft, Margin = new Padding(0, 0, 10, 0) }; var matching = assignments.Where(item => item.Status.Equals(status, StringComparison.OrdinalIgnoreCase)).OrderBy(item => item.DueDate).ToArray();
            var heading = new Panel { BackColor = accent, Padding = new Padding(10, 0, 10, 0) }; heading.Controls.Add(new Label { Text = $"{status.ToUpperInvariant()}    {matching.Length}", Dock = DockStyle.Fill, ForeColor = Color.White, Font = new Font("Segoe UI", 9, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft }); var items = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true, Padding = new Padding(0, 8, 0, 0) };
            if (matching.Length == 0) items.Controls.Add(new Label { Text = "No assignments here yet.", ForeColor = Muted, AutoSize = true, Padding = new Padding(4, 8, 0, 0) });
            foreach (var item in matching)
            {
                var value = item; var card = new Panel { Width = 285, Height = 166, BackColor = Surface, Margin = new Padding(0, 0, 0, 10), Padding = new Padding(10) }; var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 5 }; layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 28)); layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 22)); layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 22)); layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
                layout.Controls.Add(new Label { Text = item.Title, ForeColor = Foreground, Font = new Font("Segoe UI", 10, FontStyle.Bold), Dock = DockStyle.Fill, AutoEllipsis = true }, 0, 0); layout.Controls.Add(new Label { Text = item.Subject, ForeColor = accent, Dock = DockStyle.Fill }, 0, 1); layout.Controls.Add(new Label { Text = $"Due {item.DueDate:dddd, MMM d}    {item.Priority} priority", ForeColor = Muted, Font = new Font("Segoe UI", 8.5f), Dock = DockStyle.Fill }, 0, 2); layout.Controls.Add(new Label { Text = string.IsNullOrWhiteSpace(item.Description) ? "No description added." : item.Description, ForeColor = Muted, Dock = DockStyle.Fill, AutoEllipsis = true }, 0, 3);
                var actions = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft, WrapContents = true, Padding = new Padding(0, 2, 0, 2), AutoScroll = false }; actions.Controls.Add(ActionButton("Edit", () => EditAssignment(value))); actions.Controls.Add(ActionButton("Delete", async () => { if (Confirm("Delete this assignment?")) { DemoDataStore.DeleteAssignment(UserId, value.AssignmentId); await RefreshCurrentSectionAsync(); } })); actions.Controls.Add(ActionButton(item.Status, () => CycleStatus(value), true)); layout.Controls.Add(actions, 0, 4); card.Controls.Add(layout); items.Controls.Add(card);
            }
            column.Controls.Add(items); column.Controls.Add(heading); void ResizeColumn() { var width = Math.Max(100, column.ClientSize.Width - 24); heading.Bounds = new Rectangle(12, 12, width, 38); items.Bounds = new Rectangle(12, 58, width, Math.Max(40, column.ClientSize.Height - 70)); } column.Resize += (_, _) => ResizeColumn(); ResizeColumn(); heading.BringToFront(); board.Controls.Add(column, index, 0);
        }
    }
    private Control ReviewerView()
    {
        var page = Page("Reviewers"); var toolbar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 58, WrapContents = false }; var reviewers = DemoDataStore.ListReviewers(UserId); var unread = reviewers.Count(item => !item.IsRead);
        toolbar.Controls.Add(new Label { Text = $"{reviewers.Count} study materials    {unread} unread", ForeColor = Muted, AutoSize = true, Padding = new Padding(4, 10, 20, 0) }); toolbar.Controls.Add(ActionButton("+ Upload Reviewer", UploadReviewerAsync, true)); page.Controls.Add(toolbar);
        var list = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true, Padding = new Padding(0, 8, 12, 12) };
        foreach (var item in reviewers)
        {
            var value = item; var card = new Panel { Width = 760, Height = 148, BackColor = Surface, Margin = new Padding(0, 0, 0, 12), Padding = new Padding(14) }; var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 4 }; layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100)); layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 250)); layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 26)); layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 24)); layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
            layout.Controls.Add(new Label { Text = $"{(item.IsRead ? "" : "● ")}  {item.Title}", ForeColor = Foreground, Font = new Font("Segoe UI", 10, FontStyle.Bold), Dock = DockStyle.Fill, AutoEllipsis = true }, 0, 0); layout.Controls.Add(new Label { Text = $"{item.Subject}    {item.Category ?? "Study material"}    {item.FileName}", ForeColor = Muted, Dock = DockStyle.Fill, AutoEllipsis = true }, 0, 1); layout.Controls.Add(new Label { Text = string.IsNullOrWhiteSpace(item.Content) ? "No reviewer notes yet. Select Edit to add notes, or Preview to open the material." : Preview(item.Content, 120), ForeColor = Muted, Dock = DockStyle.Fill, AutoEllipsis = true }, 0, 2);
            var actions = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft, WrapContents = true, Padding = new Padding(0, 2, 0, 2), AutoScroll = false }; actions.Controls.Add(ActionButton("Preview", () => PreviewReviewer(value), true)); actions.Controls.Add(ActionButton(item.IsRead ? "Mark unread" : "Mark read", async () => { DemoDataStore.SetReviewerRead(UserId, value.ReviewerId, !value.IsRead); await RefreshCurrentSectionAsync(); })); actions.Controls.Add(ActionButton("Edit", () => EditReviewer(value))); actions.Controls.Add(ActionButton("Delete", async () => { if (Confirm("Delete this reviewer?")) { new FileStorage().Delete(value.FilePath); DemoDataStore.DeleteReviewer(UserId, value.ReviewerId); await RefreshCurrentSectionAsync(); } })); layout.Controls.Add(actions, 0, 3); layout.SetColumnSpan(actions, 2); card.Controls.Add(layout); list.Controls.Add(card);
        }
        if (list.Controls.Count == 0) list.Controls.Add(Empty("No study materials uploaded yet.", UploadReviewerAsync, "Upload your first reviewer")); page.Controls.Add(list); return page;
    }
    private static FlowLayoutPanel Rows(Control page) { var list = new FlowLayoutPanel { Top = 58, Left = 0, Width = 980, Height = 480, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true }; page.Controls.Add(list); return list; }
    private void AddRow(Control list, string text, Action edit, Action delete) { var row = new FlowLayoutPanel { Width = 950, Height = 48 }; row.Controls.Add(new Label { Text = text, Width = 650, ForeColor = Foreground, Padding = new Padding(4, 10, 0, 0) }); row.Controls.Add(ActionButton("Edit", edit)); row.Controls.Add(ActionButton("Delete", delete)); list.Controls.Add(row); }
    private Control Empty(string message, Action action, string actionText) { var panel = new Panel { Width = 700, Height = 120, BackColor = Surface, Padding = new Padding(20) }; panel.Controls.Add(new Label { Text = "  " + message, AutoSize = true, ForeColor = Foreground, Font = new Font("Segoe UI", 10), Location = new Point(20, 18) }); panel.Controls.Add(ActionButton(actionText, action, true)); panel.Controls[1].Location = new Point(20, 55); return panel; }

    private Control ProfileView() { var page = Page("Profile"); var card = Card("Student profile"); card.Width = 650; card.Height = 360; var flow = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false }; var name = Input(User.FullName); var email = Input(User.Email); var program = Input(User.Program); var bio = Input(User.Bio); var goals = Input(User.AcademicGoals); flow.Controls.AddRange(new Control[] { new Label { Text = "Name", ForeColor = Foreground }, name, new Label { Text = "Email", ForeColor = Foreground }, email, new Label { Text = "Course / Program", ForeColor = Foreground }, program, new Label { Text = "Bio", ForeColor = Foreground }, bio, new Label { Text = "Academic goals", ForeColor = Foreground }, goals, ActionButton("Save Profile", () => { var updated = User with { FullName = name.Text.Trim(), Username = name.Text.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? User.Username, Email = email.Text.Trim(), Program = program.Text.Trim(), Bio = bio.Text.Trim(), AcademicGoals = goals.Text.Trim() }; DemoDataStore.UpdateProfile(updated); SessionManager.Update(updated); RefreshHeader(); Toast("Profile updated"); }, true) }); card.Controls.Add(flow); page.Controls.Add(card); return page; }
    private Control SettingsView() { var page = Page("Settings"); var card = Card("Preferences"); card.Width = 650; card.Height = 280; var flow = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false }; var theme = new CheckBox { Text = "Dark mode", Checked = darkMode, ForeColor = Foreground, AutoSize = true, Height = 40 }; theme.CheckedChanged += (_, _) => { if (theme.Focused && theme.Checked != darkMode) ToggleTheme(); }; flow.Controls.Add(theme); flow.Controls.Add(new CheckBox { Text = "Enable study reminders", Checked = true, ForeColor = Foreground, AutoSize = true, Height = 40 }); flow.Controls.Add(new CheckBox { Text = "Show completed tasks", Checked = true, ForeColor = Foreground, AutoSize = true, Height = 40 }); flow.Controls.Add(ActionButton("Reset Demo Data", () => { if (Confirm("Reset all demo data?")) { DemoDataStore.Reset(); SessionManager.Update(DemoDataStore.DemoUser); darkMode = false; RefreshHeader(); ShowSection("Dashboard"); Toast("Demo data reset"); } }, false)); card.Controls.Add(flow); page.Controls.Add(card); return page; }
    private static TextBox Input(string value) => new() { Text = value, Width = 440, Height = 28 };

    private static string StatusLabel(string status) => status.Equals("Pending", StringComparison.OrdinalIgnoreCase) ? "To do" : status;

    private async void CycleTaskStatus(PlannerTask item)
    {
        var next = item.Status switch
        {
            "Pending" => "In Progress",
            "In Progress" => "Completed",
            _ => "Pending"
        };
        var updated = item with { Status = next, CompletedAt = next == "Completed" ? DateTime.UtcNow : null };
        DemoDataStore.SaveTask(updated);
        try { await studyTaskRepository.SaveAsync(updated); }
        catch (MySqlConnector.MySqlException) { }
        Toast($"Task moved to {StatusLabel(next)}");
        await RefreshCurrentSectionAsync();
        ShowSection("Study Planner");
    }

    private async void EditNote(Note? note) { using var dialog = new NoteEditor(note); ThemeDialog(dialog); if (dialog.ShowDialog(this) != DialogResult.OK) return; var value = new Note(note?.NoteId ?? 0, UserId, dialog.TitleValue, dialog.SubjectValue, dialog.ContentValue, note?.IsPinned ?? false, note?.IsFavorite ?? false, note?.CreatedAt ?? DateTime.UtcNow, DateTime.UtcNow); DemoDataStore.SaveNote(value); try { await noteRepository.SaveAsync(value); Toast("Note saved"); } catch (MySqlConnector.MySqlException) { Toast("Note saved locally"); } await RefreshCurrentSectionAsync(); }

    private static string Preview(string? content, int length) { var value = string.Join(" ", (content ?? string.Empty).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)); return value.Length <= length ? value : value[..length].TrimEnd() + "..."; }
    private static bool IsTextReviewer(string? extension) => extension?.Equals(".txt", StringComparison.OrdinalIgnoreCase) == true || extension?.Equals(".md", StringComparison.OrdinalIgnoreCase) == true || extension?.Equals(".rtf", StringComparison.OrdinalIgnoreCase) == true;
    private async void EditSchedule(ScheduleItem? item) { using var dialog = new ScheduleEditor(item); ThemeDialog(dialog); if (dialog.ShowDialog(this) != DialogResult.OK) return; var value = new ScheduleItem(item?.ScheduleId ?? 0, UserId, dialog.TitleValue, "Class", dialog.SubjectValue, dialog.StartsAt, dialog.EndsAt, dialog.LocationValue); DemoDataStore.SaveSchedule(value); try { await scheduleRepository.SaveAsync(value); Toast("Schedule saved"); } catch (MySqlConnector.MySqlException) { Toast("Schedule saved locally"); } await RefreshCurrentSectionAsync(); }
    private async void EditTask(PlannerTask? item) { using var dialog = new TaskEditor(item); ThemeDialog(dialog); if (dialog.ShowDialog(this) != DialogResult.OK) return; var value = new PlannerTask(item?.PlannerId ?? 0, UserId, dialog.TaskNameValue, dialog.DescriptionValue, dialog.DueDateValue, dialog.PriorityValue, dialog.StatusValue, item?.CreatedAt ?? DateTime.UtcNow); DemoDataStore.SaveTask(value); try { await studyTaskRepository.SaveAsync(value); Toast("Task saved"); } catch (MySqlConnector.MySqlException) { Toast("Task saved locally"); } await RefreshCurrentSectionAsync(); }
    private async void EditAssignment(Assignment? item) { using var dialog = new AssignmentEditor(item); ThemeDialog(dialog); if (dialog.ShowDialog(this) != DialogResult.OK) return; var value = new Assignment(item?.AssignmentId ?? 0, UserId, dialog.SubjectValue, dialog.TitleValue, dialog.DescriptionValue, dialog.DueDateValue, dialog.PriorityValue, dialog.StatusValue, item?.CreatedAt ?? DateTime.UtcNow); DemoDataStore.SaveAssignment(value); try { await assignmentRepository.SaveAsync(value); Toast("Assignment saved"); } catch (MySqlConnector.MySqlException) { Toast("Assignment saved locally"); } await RefreshCurrentSectionAsync(); }
    private async void UploadReviewerAsync()
    {
        using var picker = new OpenFileDialog { Filter = "Reviewer files|*.pdf;*.docx;*.ppt;*.pptx", Title = "Choose a reviewer file" }; if (picker.ShowDialog(this) != DialogResult.OK) return;
        using var editor = new ReviewerEditor(null, Path.GetFileNameWithoutExtension(picker.FileName), Path.GetExtension(picker.FileName).TrimStart('.').ToUpperInvariant()); ThemeDialog(editor); if (editor.ShowDialog(this) != DialogResult.OK) return;
        try { await reviewerService.UploadAsync(UserId, editor.TitleValue, editor.SubjectValue, editor.CategoryValue, picker.FileName); Toast("Reviewer uploaded"); ShowSection("Reviewers"); } catch (Exception exception) { MessageBox.Show(exception.Message, "Reviewer upload", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
    }
    private void EditReviewer(Reviewer? item) { using var dialog = new ReviewerEditor(item); ThemeDialog(dialog); if (dialog.ShowDialog(this) != DialogResult.OK) return; DemoDataStore.SaveReviewer(new Reviewer(item?.ReviewerId ?? 0, UserId, dialog.TitleValue, dialog.SubjectValue, dialog.CategoryValue, item?.FileName ?? "", item?.FilePath ?? "", item?.UploadedAt ?? DateTime.UtcNow, item?.IsRead ?? false, dialog.ContentValue)); Toast("Reviewer saved"); ShowSection(section); }
    private void PreviewReviewer(Reviewer item)
    {
        using var dialog = new Form { Text = $"Preview  {item.Title}", Width = 760, Height = 600, StartPosition = FormStartPosition.CenterParent, FormBorderStyle = FormBorderStyle.SizableToolWindow, BackColor = Color.White };
        var header = new Panel { Dock = DockStyle.Top, Height = 72, Padding = new Padding(18, 12, 18, 8), BackColor = Color.White }; header.Controls.Add(new Label { Text = $"{item.Title}\n{item.Subject}    {item.Category ?? "Study material"}    {item.FileName}", Dock = DockStyle.Fill, ForeColor = TextColor, Font = new Font("Segoe UI", 10, FontStyle.Bold) });
        var storedPath = new FileStorage().Resolve(item.FilePath); var extension = Path.GetExtension(item.FileName); var filePreview = string.Empty; if (IsTextReviewer(extension) && File.Exists(storedPath)) { try { filePreview = File.ReadAllText(storedPath); } catch (IOException) { filePreview = string.Empty; } } var content = new RichTextBox { Dock = DockStyle.Fill, ReadOnly = true, Text = !string.IsNullOrWhiteSpace(filePreview) ? filePreview : string.IsNullOrWhiteSpace(item.Content) ? "No in-app text preview is available for this file. Use Open file to view the original material, or Edit to add reviewer notes." : item.Content, Font = new Font("Segoe UI", 11), Padding = new Padding(18), BackColor = Color.White, BorderStyle = BorderStyle.None };
        var actions = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 52, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(12, 8, 12, 8) }; if (!string.IsNullOrWhiteSpace(item.FilePath) && File.Exists(storedPath)) { var open = new Button { Text = "Open file", Width = 100, Height = 34, BackColor = Blue, ForeColor = Color.White, FlatStyle = FlatStyle.Flat }; open.FlatAppearance.BorderSize = 0; open.Click += (_, _) => System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(storedPath) { UseShellExecute = true }); actions.Controls.Add(open); } actions.Controls.Add(new Button { Text = "Close", Width = 90, Height = 34, DialogResult = DialogResult.Cancel }); dialog.Controls.Add(content); dialog.Controls.Add(actions); dialog.Controls.Add(header); ThemeDialog(dialog); dialog.ShowDialog(this); DemoDataStore.SetReviewerRead(UserId, item.ReviewerId, true); ShowSection("Reviewers");
    }
    private void DeleteNote(Note note, Action reload) { if (!Confirm("Delete this note?")) return; DemoDataStore.DeleteNote(UserId, note.NoteId); Toast("Note deleted"); reload(); }
    private async void CycleStatus(Assignment item) { var next = item.Status switch { "Pending" => "In Progress", "In Progress" => "Completed", _ => "Pending" }; DemoDataStore.SetAssignmentStatus(UserId, item.AssignmentId, next); Toast("Assignment status updated"); await RefreshCurrentSectionAsync(); }
    private void ToggleTheme()
    {
        darkMode = !darkMode;
        DemoDataStore.SetDarkMode(darkMode);
        ShowSection(section);
        ApplyThemeColors(this);
        if (themeButton is not null)
        {
            themeButton.Text = darkMode ? "Light" : "Dark";
            themeButton.ForeColor = Foreground;
            themeButton.BackColor = Soft;
        }
        notificationButton.ForeColor = Foreground;
        accountLabel.ForeColor = Foreground;
    }
    private void ApplyThemeColors(Control control)
    {
        if (ReferenceEquals(control, sidebar)) return;
        if (Equals(control.Tag, "main") || Equals(control.Tag, "header")) control.BackColor = Canvas;
        if (control is TextBoxBase or ComboBox or ListBox) { control.BackColor = Surface; control.ForeColor = Foreground; }
        else if (control is Label label && (label.ForeColor == TextColor || label.ForeColor == Muted)) label.ForeColor = Foreground;
        else if (control is ProgressBar progress) { progress.BackColor = Soft; progress.ForeColor = Blue; }
        else if (control is Button button) { button.ForeColor = button.BackColor == Blue ? Color.White : Foreground; if (button.BackColor != Blue) button.BackColor = Soft; }
        foreach (Control child in control.Controls) ApplyThemeColors(child);
    }
    private void ThemeDialog(Form dialog)
    {
        dialog.BackColor = Canvas;
        dialog.ForeColor = Foreground;
        ApplyDialogTheme(dialog);
    }
    private void ApplyDialogTheme(Control control)
    {
        if (control is TextBoxBase or ComboBox or ListBox or RichTextBox)
        {
            control.BackColor = Surface;
            control.ForeColor = Foreground;
        }
        else if (control is Button button)
        {
            if (button.BackColor != Blue) button.BackColor = Soft;
            button.ForeColor = button.BackColor == Blue ? Color.White : Foreground;
        }
        else if (control is Label)
        {
            control.ForeColor = Foreground;
        }
        else if (control is Panel or TableLayoutPanel or FlowLayoutPanel)
        {
            control.BackColor = Canvas;
            control.ForeColor = Foreground;
        }

        foreach (Control child in control.Controls) ApplyDialogTheme(child);
    }
    private void RefreshHeader() { notificationButton.Text = "  " + DemoDataStore.UnreadNotificationCountForUser(UserId); accountLabel.Text = $"  {User.FullName}  "; }
    private string Greeting() => DateTime.Now.Hour < 12 ? "Good Morning" : DateTime.Now.Hour < 18 ? "Good Afternoon" : "Good Evening";
    private void Toast(string text) { new ToolTip().Show(text, this, Width - 270, Height - 100, 2200); }
    private bool Confirm(string text) => MessageBox.Show(text, "QStudy Hub", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;
    private void Logout() { if (!Confirm("Are you sure you want to log out?")) return; SessionManager.End(); Hide(); using var login = new Login(); login.ShowDialog(); Close(); }

    private void SearchChanged(object? sender, EventArgs e) { var query = searchBox.Text.Trim(); if (query.Length < 2) return; var results = DemoDataStore.Search(UserId, query); var menu = new ContextMenuStrip(); if (results.Count == 0) menu.Items.Add("No results  try another search"); foreach (var group in results.GroupBy(x => x.Category)) { menu.Items.Add(new ToolStripLabel(group.Key)); foreach (var result in group) { var value = result; var item = new ToolStripMenuItem($"  {value.Title}  {value.Description}"); item.Click += (_, _) => { ShowSection(value.Category); searchBox.Clear(); }; menu.Items.Add(item); } } menu.Show(searchBox, new Point(0, searchBox.Height)); }
    private void Notifications(Control owner) { var menu = new ContextMenuStrip(); var items = DemoDataStore.NotificationsForUser(UserId); if (items.Count == 0) menu.Items.Add("You're all caught up!"); foreach (var value in items.Take(6)) { var item = value; var entry = new ToolStripMenuItem((item.IsRead ? "  " : " ") + item.Message); entry.Click += (_, _) => { DemoDataStore.MarkNotificationRead(UserId, item.NotificationId); RefreshHeader(); }; menu.Items.Add(entry); } if (DemoDataStore.UnreadNotificationCountForUser(UserId) > 0) { menu.Items.Add(new ToolStripSeparator()); var all = new ToolStripMenuItem("Mark all as read"); all.Click += (_, _) => { DemoDataStore.MarkAllNotificationsRead(UserId); RefreshHeader(); }; menu.Items.Add(all); } menu.Show(owner, new Point(0, owner.Height)); }
    private void ProfileMenu(Control owner) { var menu = new ContextMenuStrip(); var profile = new ToolStripMenuItem("My Profile"); profile.Click += (_, _) => ShowSection("Profile"); menu.Items.Add(profile); var settings = new ToolStripMenuItem("Settings"); settings.Click += (_, _) => ShowSection("Settings"); menu.Items.Add(settings); menu.Items.Add(new ToolStripSeparator()); var logout = new ToolStripMenuItem("Logout"); logout.Click += (_, _) => Logout(); menu.Items.Add(logout); menu.Show(owner, new Point(0, owner.Height)); }

    private sealed class NoteEditor : Form
    {
        private readonly TextBox titleInput = new();
        private readonly TextBox subjectInput = new();
        private readonly RichTextBox contentInput = new();
        public string TitleValue => titleInput.Text.Trim();
        public string SubjectValue => subjectInput.Text.Trim();
        public string ContentValue => contentInput.Text.Trim();

        public NoteEditor(Note? note)
        {
            Text = note is null ? "Create note" : "Edit note"; Width = 620; Height = 540; MinimumSize = new Size(520, 430); StartPosition = FormStartPosition.CenterParent; FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = false; MinimizeBox = false; BackColor = Color.White; KeyPreview = true;
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 8, Padding = new Padding(24), BackColor = Color.White };
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize)); layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 34)); layout.RowStyles.Add(new RowStyle(SizeType.AutoSize)); layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 34)); layout.RowStyles.Add(new RowStyle(SizeType.AutoSize)); layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 18)); layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
            layout.Controls.Add(new Label { Text = "Title", AutoSize = true, ForeColor = TextColor, Font = new Font("Segoe UI", 9, FontStyle.Bold) }, 0, 0); layout.Controls.Add(titleInput, 0, 1);
            layout.Controls.Add(new Label { Text = "Subject", AutoSize = true, ForeColor = TextColor, Font = new Font("Segoe UI", 9, FontStyle.Bold) }, 0, 2); layout.Controls.Add(subjectInput, 0, 3);
            layout.Controls.Add(new Label { Text = "Content", AutoSize = true, ForeColor = TextColor, Font = new Font("Segoe UI", 9, FontStyle.Bold) }, 0, 4); layout.Controls.Add(contentInput, 0, 5);
            titleInput.Text = note?.Title ?? string.Empty; subjectInput.Text = note?.Subject ?? string.Empty; contentInput.Text = note?.Content ?? string.Empty; titleInput.Dock = DockStyle.Fill; subjectInput.Dock = DockStyle.Fill; contentInput.Dock = DockStyle.Fill; contentInput.Multiline = true; contentInput.ScrollBars = RichTextBoxScrollBars.Vertical; contentInput.Font = new Font("Segoe UI", 10); contentInput.BorderStyle = BorderStyle.FixedSingle;
            var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft, WrapContents = false }; var save = new Button { Text = "Save note", Width = 110, Height = 34, BackColor = Blue, ForeColor = Color.White, FlatStyle = FlatStyle.Flat }; save.FlatAppearance.BorderSize = 0; save.Click += (_, _) => { if (string.IsNullOrWhiteSpace(TitleValue) || string.IsNullOrWhiteSpace(SubjectValue)) { MessageBox.Show("Enter a title and subject before saving.", "Note", MessageBoxButtons.OK, MessageBoxIcon.Information); return; } DialogResult = DialogResult.OK; }; var cancel = new Button { Text = "Cancel", Width = 90, Height = 34, DialogResult = DialogResult.Cancel, FlatStyle = FlatStyle.Flat }; buttons.Controls.Add(save); buttons.Controls.Add(cancel); layout.Controls.Add(buttons, 0, 7); Controls.Add(layout); AcceptButton = save; CancelButton = cancel; Shown += (_, _) => { titleInput.Focus(); titleInput.SelectAll(); };
        }
    }

    private sealed class ReviewerEditor : Form
    {
        private readonly TextBox titleInput = new(); private readonly TextBox subjectInput = new(); private readonly TextBox categoryInput = new(); private readonly RichTextBox contentInput = new();
        public string TitleValue => titleInput.Text.Trim(); public string SubjectValue => subjectInput.Text.Trim(); public string CategoryValue => categoryInput.Text.Trim(); public string ContentValue => contentInput.Text.Trim();
        public ReviewerEditor(Reviewer? item, string? defaultTitle = null, string? defaultCategory = null)
        {
            Text = item is null ? "Add reviewer" : "Edit reviewer"; Width = 600; Height = 500; StartPosition = FormStartPosition.CenterParent; FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = false; MinimizeBox = false; BackColor = Color.White;
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 6, Padding = new Padding(24), BackColor = Color.White }; layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 115)); layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100)); for (var i = 0; i < 3; i++) layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 40)); layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 18)); layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
            titleInput.Text = item?.Title ?? defaultTitle ?? "New reviewer"; subjectInput.Text = item?.Subject ?? "General"; categoryInput.Text = item?.Category ?? defaultCategory ?? "Study material"; contentInput.Text = item?.Content ?? string.Empty; contentInput.Multiline = true; contentInput.ScrollBars = RichTextBoxScrollBars.Vertical; contentInput.Font = new Font("Segoe UI", 10);
            AddField("Title", titleInput, 0); AddField("Subject", subjectInput, 1); AddField("Type", categoryInput, 2); layout.Controls.Add(new Label { Text = "Summary", AutoSize = true, Anchor = AnchorStyles.Left, ForeColor = TextColor, Font = new Font("Segoe UI", 9, FontStyle.Bold) }, 0, 3); contentInput.Dock = DockStyle.Fill; layout.Controls.Add(contentInput, 1, 3);
            var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft, WrapContents = false }; var save = new Button { Text = "Save reviewer", Width = 120, Height = 34, BackColor = Blue, ForeColor = Color.White, FlatStyle = FlatStyle.Flat }; save.FlatAppearance.BorderSize = 0; save.Click += (_, _) => { if (string.IsNullOrWhiteSpace(TitleValue) || string.IsNullOrWhiteSpace(SubjectValue)) { MessageBox.Show("Enter a title and subject before saving.", "Reviewer", MessageBoxButtons.OK, MessageBoxIcon.Information); return; } DialogResult = DialogResult.OK; }; buttons.Controls.Add(save); buttons.Controls.Add(new Button { Text = "Cancel", Width = 90, Height = 34, DialogResult = DialogResult.Cancel }); layout.Controls.Add(buttons, 1, 5); Controls.Add(layout); AcceptButton = save; CancelButton = (Button)buttons.Controls[1]; Shown += (_, _) => { titleInput.Focus(); titleInput.SelectAll(); };
            void AddField(string label, Control input, int row) { layout.Controls.Add(new Label { Text = label, AutoSize = true, Anchor = AnchorStyles.Left, ForeColor = TextColor, Font = new Font("Segoe UI", 9, FontStyle.Bold) }, 0, row); input.Dock = DockStyle.Fill; layout.Controls.Add(input, 1, row); }
        }
    }

    private sealed class AssignmentEditor : Form
    {
        private readonly TextBox titleInput = new(); private readonly TextBox subjectInput = new(); private readonly RichTextBox descriptionInput = new(); private readonly DateTimePicker dueDateInput = new(); private readonly ComboBox priorityInput = new(); private readonly ComboBox statusInput = new();
        public string TitleValue => titleInput.Text.Trim(); public string SubjectValue => subjectInput.Text.Trim(); public string DescriptionValue => descriptionInput.Text.Trim(); public DateTime DueDateValue => dueDateInput.Value.Date; public string PriorityValue => priorityInput.Text; public string StatusValue => statusInput.Text;
        public AssignmentEditor(Assignment? item)
        {
            Text = item is null ? "Add assignment" : "Edit assignment"; Width = 580; Height = 520; StartPosition = FormStartPosition.CenterParent; FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = false; MinimizeBox = false; BackColor = Color.White;
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 8, Padding = new Padding(24), BackColor = Color.White }; layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 115)); layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100)); for (var i = 0; i < 5; i++) layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 40)); layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 18)); layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
            titleInput.Text = item?.Title ?? "New assignment"; subjectInput.Text = item?.Subject ?? "Mathematics"; dueDateInput.Value = item?.DueDate ?? DateTime.Today.AddDays(7); priorityInput.Items.AddRange(new object[] { "Low", "Medium", "High" }); priorityInput.SelectedItem = item?.Priority ?? "Medium"; statusInput.Items.AddRange(new object[] { "Pending", "In Progress", "Completed" }); statusInput.SelectedItem = item?.Status ?? "Pending"; descriptionInput.Text = item?.Description ?? string.Empty; descriptionInput.Multiline = true; descriptionInput.ScrollBars = RichTextBoxScrollBars.Vertical; descriptionInput.Font = new Font("Segoe UI", 10);
            AddField("Title", titleInput, 0); AddField("Subject", subjectInput, 1); AddField("Due date", dueDateInput, 2); AddField("Priority", priorityInput, 3); AddField("Status", statusInput, 4); layout.Controls.Add(new Label { Text = "Description", AutoSize = true, Anchor = AnchorStyles.Left, ForeColor = TextColor, Font = new Font("Segoe UI", 9, FontStyle.Bold) }, 0, 5); descriptionInput.Dock = DockStyle.Fill; layout.Controls.Add(descriptionInput, 1, 5);
            var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft, WrapContents = false }; var save = new Button { Text = "Save assignment", Width = 130, Height = 34, BackColor = Blue, ForeColor = Color.White, FlatStyle = FlatStyle.Flat }; save.FlatAppearance.BorderSize = 0; save.Click += (_, _) => { if (string.IsNullOrWhiteSpace(TitleValue) || string.IsNullOrWhiteSpace(SubjectValue)) { MessageBox.Show("Enter a title and subject before saving.", "Assignment", MessageBoxButtons.OK, MessageBoxIcon.Information); return; } DialogResult = DialogResult.OK; }; buttons.Controls.Add(save); buttons.Controls.Add(new Button { Text = "Cancel", Width = 90, Height = 34, DialogResult = DialogResult.Cancel }); layout.Controls.Add(buttons, 1, 7); Controls.Add(layout); AcceptButton = save; CancelButton = (Button)buttons.Controls[1]; Shown += (_, _) => { titleInput.Focus(); titleInput.SelectAll(); };
            void AddField(string label, Control input, int row) { layout.Controls.Add(new Label { Text = label, AutoSize = true, Anchor = AnchorStyles.Left, ForeColor = TextColor, Font = new Font("Segoe UI", 9, FontStyle.Bold) }, 0, row); input.Dock = DockStyle.Fill; layout.Controls.Add(input, 1, row); }
        }
    }

    private sealed class ScheduleEditor : Form
    {
        private readonly TextBox titleInput = new();
        private readonly TextBox subjectInput = new();
        private readonly TextBox locationInput = new();
        private readonly DateTimePicker dateInput = new();
        private readonly DateTimePicker startInput = new();
        private readonly DateTimePicker endInput = new();
        public string TitleValue => titleInput.Text.Trim();
        public string SubjectValue => subjectInput.Text.Trim();
        public string LocationValue => locationInput.Text.Trim();
        public DateTime StartsAt => dateInput.Value.Date + startInput.Value.TimeOfDay;
        public DateTime EndsAt => dateInput.Value.Date + endInput.Value.TimeOfDay;

        public ScheduleEditor(ScheduleItem? item)
        {
            var start = item?.StartsAt ?? DateTime.Today.AddDays(1).AddHours(8); var end = item?.EndsAt ?? start.AddHours(2);
            Text = item is null ? "Add schedule" : "Edit schedule"; Width = 560; Height = 470; StartPosition = FormStartPosition.CenterParent; FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = false; MinimizeBox = false; BackColor = Color.White;
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 8, Padding = new Padding(24), BackColor = Color.White };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 115)); layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100)); for (var i = 0; i < 6; i++) layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42)); layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
            AddField("Title", titleInput, 0); AddField("Subject", subjectInput, 1); AddField("Date", dateInput, 2); AddField("Start time", startInput, 3); AddField("End time", endInput, 4); AddField("Location", locationInput, 5);
            titleInput.Text = item?.Title ?? "Mathematics"; subjectInput.Text = item?.Subject ?? "Math"; locationInput.Text = item?.Location ?? "Room 101"; dateInput.Value = start.Date; startInput.Value = DateTime.Today.Add(start.TimeOfDay); endInput.Value = DateTime.Today.Add(end.TimeOfDay); dateInput.Format = DateTimePickerFormat.Long; startInput.Format = DateTimePickerFormat.Time; endInput.Format = DateTimePickerFormat.Time; startInput.ShowUpDown = true; endInput.ShowUpDown = true;
            var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft, WrapContents = false }; var save = new Button { Text = "Save schedule", Width = 120, Height = 34, BackColor = Blue, ForeColor = Color.White, FlatStyle = FlatStyle.Flat }; save.FlatAppearance.BorderSize = 0; save.Click += (_, _) => { if (string.IsNullOrWhiteSpace(TitleValue) || string.IsNullOrWhiteSpace(SubjectValue)) { MessageBox.Show("Enter a title and subject before saving.", "Schedule", MessageBoxButtons.OK, MessageBoxIcon.Information); return; } if (EndsAt <= StartsAt) { MessageBox.Show("The end time must be after the start time.", "Schedule", MessageBoxButtons.OK, MessageBoxIcon.Information); return; } DialogResult = DialogResult.OK; }; buttons.Controls.Add(save); buttons.Controls.Add(new Button { Text = "Cancel", Width = 90, Height = 34, DialogResult = DialogResult.Cancel }); layout.Controls.Add(buttons, 1, 7); Controls.Add(layout); AcceptButton = save; CancelButton = (Button)buttons.Controls[1]; Shown += (_, _) => { titleInput.Focus(); titleInput.SelectAll(); };

            void AddField(string label, Control input, int row) { layout.Controls.Add(new Label { Text = label, AutoSize = true, Anchor = AnchorStyles.Left, ForeColor = TextColor, Font = new Font("Segoe UI", 9, FontStyle.Bold) }, 0, row); input.Dock = DockStyle.Fill; layout.Controls.Add(input, 1, row); }
        }
    }

    private sealed class Editor : Form
    {
        private readonly List<TextBox> inputs = new(); public string[] Values => inputs.Select(x => x.Text.Trim()).ToArray();
        public Editor(string title, params (string Label, string Value)[] fields)
        { Text = title; Width = 480; Height = Math.Max(210, fields.Length * 70 + 90); StartPosition = FormStartPosition.CenterParent; FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = false; MinimizeBox = false; KeyPreview = true; var flow = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, Padding = new Padding(18) }; foreach (var field in fields) { flow.Controls.Add(new Label { Text = field.Label, AutoSize = true }); var input = new TextBox { Text = field.Value, Width = 420, Height = 28 }; inputs.Add(input); flow.Controls.Add(input); } var buttons = new FlowLayoutPanel { Width = 420, Height = 42, FlowDirection = FlowDirection.RightToLeft }; var save = new Button { Text = "Save", DialogResult = DialogResult.OK, Width = 90, Height = 36 }; var cancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel, Width = 90, Height = 36 }; buttons.Controls.Add(save); buttons.Controls.Add(cancel); flow.Controls.Add(buttons); Controls.Add(flow); AcceptButton = save; CancelButton = cancel; Shown += (_, _) => { if (inputs.Count > 0) { inputs[0].Focus(); inputs[0].SelectAll(); } }; KeyDown += (_, e) => { if (e.KeyCode == Keys.Escape) DialogResult = DialogResult.Cancel; }; }
    }
}


