using QStudy_Hub.Models;
using QStudy_Hub.Repositories;
using QStudy_Hub.Services;
using QStudy_Hub.Utilities;

namespace QStudy_Hub.Forms;

public abstract class ModuleForm : Form
{
    protected readonly int UserId;
    protected readonly FlowLayoutPanel Layout = new() { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, Padding = new Padding(18), WrapContents = false, AutoScroll = true };
    protected ModuleForm(string title)
    {
        UserId = SessionManager.RequireUserId(); Text = title; Width = 900; Height = 600; StartPosition = FormStartPosition.CenterParent; Controls.Add(Layout);
    }
    protected Label Heading(string text) => new() { Text = text, AutoSize = true, Font = new Font("Segoe UI", 18F, FontStyle.Bold), Margin = new Padding(0, 0, 0, 16) };
}

public sealed class ReviewersForm : ModuleForm
{
    private readonly ReviewerService service = new(); private readonly ListBox list=new(){Width=820,Height=350}; private IReadOnlyList<Reviewer> reviewers=Array.Empty<Reviewer>();
    public ReviewersForm() : base("Reviewers") { Layout.Controls.Add(Heading("Reviewer files")); var upload=new Button{Text="Upload PDF, DOCX, PPT, or PPTX"};upload.Click+=async(_,_)=>await UploadAsync();var open=new Button{Text="Open selected"};open.Click+=(_,_)=>OpenSelected();var delete=new Button{Text="Delete selected"};delete.Click+=async(_,_)=>await DeleteSelectedAsync();Layout.Controls.Add(upload);Layout.Controls.Add(open);Layout.Controls.Add(delete);Layout.Controls.Add(list);Load+=async(_,_)=>await ReloadAsync(); }
    private async Task ReloadAsync(){try{reviewers=await service.ListAsync(UserId);list.Items.Clear();foreach(var item in reviewers)list.Items.Add($"{item.Title} — {item.Subject} — {item.FileName}");}catch(MySqlConnector.MySqlException){reviewers=Array.Empty<Reviewer>();list.Items.Clear();list.Items.Add("No uploaded reviewers yet. Use Upload to add a file.");}}
    private async Task UploadAsync(){using var dialog=new OpenFileDialog{Filter="Reviewer files|*.pdf;*.docx;*.ppt;*.pptx"};if(dialog.ShowDialog(this)!=DialogResult.OK)return;using var prompt=new TextPrompt("Reviewer title");if(prompt.ShowDialog(this)!=DialogResult.OK)return;try{await service.UploadAsync(UserId,prompt.Value,"General",null,dialog.FileName);await ReloadAsync();}catch(Exception ex){MessageBox.Show(ex.Message,"Reviewers",MessageBoxButtons.OK,MessageBoxIcon.Warning);}}
    private void OpenSelected(){if(list.SelectedIndex<0)return;var path=new FileStorage().Resolve(reviewers[list.SelectedIndex].FilePath);if(File.Exists(path))System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(path){UseShellExecute=true});}
    private async Task DeleteSelectedAsync(){if(list.SelectedIndex<0||list.SelectedIndex>=reviewers.Count)return;try{await new ReviewerRepository().DeleteAsync(UserId,reviewers[list.SelectedIndex].ReviewerId);}catch(MySqlConnector.MySqlException){}new FileStorage().Delete(reviewers[list.SelectedIndex].FilePath);await ReloadAsync();}
}

public sealed class PlannerForm : ModuleForm
{
    private readonly ListBox list=new(){Width=820,Height=420}; private readonly PlannerRepository repository=new();
    public PlannerForm():base("Study Planner"){Layout.Controls.Add(Heading("Study planner"));Layout.Controls.Add(list);Load+=async(_,_)=>await ReloadAsync();}
    private async Task ReloadAsync(){try{list.Items.Clear();foreach(var task in await repository.ListAsync(UserId))list.Items.Add($"{task.DueDate:d}  {task.Status}  {task.TaskName}");}catch(MySqlConnector.MySqlException){list.Items.Clear();foreach(var task in DemoDataStore.SnapshotForUser(UserId).PlannerTasks)list.Items.Add($"{task.DueDate:d}  {task.Status}  {task.TaskName}");}}
}

public sealed class AssignmentsForm : ModuleForm
{
    private readonly ListBox list=new(){Width=820,Height=420}; private readonly AssignmentRepository repository=new();
    public AssignmentsForm():base("Assignments"){Layout.Controls.Add(Heading("Assignments"));var complete=new Button{Text="Mark selected complete"};complete.Click+=async(_,_)=>await CompleteAsync();Layout.Controls.Add(complete);Layout.Controls.Add(list);Load+=async(_,_)=>await ReloadAsync();}
    private async Task ReloadAsync(){try{list.Items.Clear();foreach(var item in await repository.ListAsync(UserId))list.Items.Add($"{item.DueDate:d}  {item.Status}  {item.Title}");}catch(MySqlConnector.MySqlException){list.Items.Clear();foreach(var item in DemoDataStore.SnapshotForUser(UserId).LatestAssignments)list.Items.Add($"{item.DueDate:d}  {item.Status}  {item.Title}");}}
    private async Task CompleteAsync(){if(list.SelectedIndex<0)return;try{var items=await repository.ListAsync(UserId);await repository.SetStatusAsync(UserId,items[list.SelectedIndex].AssignmentId,"Completed");}catch(MySqlConnector.MySqlException){}await ReloadAsync();}
}

public sealed class ProfileForm : ModuleForm
{
    private readonly AccountService service=new(); private readonly TextBox fullName=new(){Width=400};private readonly TextBox email=new(){Width=400};
    public ProfileForm():base("Profile"){Layout.Controls.Add(Heading("Profile"));Layout.Controls.Add(new Label{Text="Full name"});Layout.Controls.Add(fullName);Layout.Controls.Add(new Label{Text="Email"});Layout.Controls.Add(email);var save=new Button{Text="Save profile"};save.Click+=async(_,_)=>{try{await service.UpdateProfileAsync(UserId,fullName.Text,email.Text,null);var profile=await service.GetProfileAsync(UserId);if(profile is not null)SessionManager.Update(profile);else if(SessionManager.CurrentUser is not null)SessionManager.Update(SessionManager.CurrentUser with { FullName=fullName.Text.Trim(), Email=email.Text.Trim() });MessageBox.Show("Profile saved.");}catch(MySqlConnector.MySqlException){if(SessionManager.CurrentUser is not null)SessionManager.Update(SessionManager.CurrentUser with { FullName=fullName.Text.Trim(), Email=email.Text.Trim() });MessageBox.Show("Profile saved locally for this session.");}catch(Exception ex){MessageBox.Show(ex.Message);}};Layout.Controls.Add(save);Load+=async(_,_)=>{try{var p=await service.GetProfileAsync(UserId);if(p is not null){fullName.Text=p.FullName;email.Text=p.Email;return;}}catch(MySqlConnector.MySqlException){}if(SessionManager.CurrentUser is not null){fullName.Text=SessionManager.CurrentUser.FullName;email.Text=SessionManager.CurrentUser.Email;}};}
}

public sealed class ForgotPasswordForm : Form
{
    public ForgotPasswordForm(){Text="Forgot Password";Width=420;Height=180;StartPosition=FormStartPosition.CenterParent;var email=new TextBox{Dock=DockStyle.Top,PlaceholderText="Email"};var request=new Button{Text="Request reset",Dock=DockStyle.Top};request.Click+=async(_,_)=>{try{var success=await new AccountService().RequestPasswordResetAsync(email.Text);MessageBox.Show(success?"A reset token was generated. Contact support to complete the reset.":"No active account matched that email.");}catch(Exception ex){MessageBox.Show(ex.Message);}};Controls.Add(request);Controls.Add(email);}
}

internal sealed class TextPrompt : Form
{
    private readonly TextBox input=new(){Dock=DockStyle.Top}; public string Value=>input.Text;
    public TextPrompt(string title){Text=title;Width=420;Height=150;StartPosition=FormStartPosition.CenterParent;var ok=new Button{Text="OK",DialogResult=DialogResult.OK,Dock=DockStyle.Bottom};Controls.Add(input);Controls.Add(ok);AcceptButton=ok;}
}
