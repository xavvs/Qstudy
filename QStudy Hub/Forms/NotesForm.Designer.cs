namespace QStudy_Hub.Forms;

partial class NotesForm
{
    private System.ComponentModel.IContainer components = null;
    private SplitContainer notesSplitContainer;
    private Panel toolbarPanel;
    private TextBox searchTextBox;
    private ComboBox subjectComboBox;
    private Button newButton;
    private Button saveButton;
    private Button deleteButton;
    private Button exportButton;
    private CheckBox pinnedCheckBox;
    private CheckBox favoriteCheckBox;
    private Label statusLabel;
    private ListBox notesListBox;
    private Panel editorPanel;
    private Label titleLabel;
    private TextBox titleTextBox;
    private Label subjectLabel;
    private TextBox subjectTextBox;
    private RichTextBox contentRichTextBox;
    private ToolStrip formattingToolStrip;
    private ToolStripButton boldToolStripButton;
    private ToolStripButton italicToolStripButton;
    private ToolStripButton underlineToolStripButton;
    private System.Windows.Forms.Timer autosaveTimer;

    protected override void Dispose(bool disposing)
    {
        if (disposing) components?.Dispose();
        base.Dispose(disposing);
    }

    private void InitializeComponent()
    {
        components = new System.ComponentModel.Container();
        notesSplitContainer = new SplitContainer();
        formattingToolStrip = new ToolStrip(); boldToolStripButton = new ToolStripButton(); italicToolStripButton = new ToolStripButton(); underlineToolStripButton = new ToolStripButton(); autosaveTimer = new System.Windows.Forms.Timer(components);
        ((System.ComponentModel.ISupportInitialize)notesSplitContainer).BeginInit(); notesSplitContainer.Panel1.SuspendLayout(); notesSplitContainer.Panel2.SuspendLayout(); notesSplitContainer.SuspendLayout(); toolbarPanel.SuspendLayout(); editorPanel.SuspendLayout(); SuspendLayout();
        notesSplitContainer.Dock = DockStyle.Fill; notesSplitContainer.Location = new Point(0, 0); notesSplitContainer.Name = "notesSplitContainer"; notesSplitContainer.Orientation = Orientation.Vertical; notesSplitContainer.SplitterDistance = 270; notesSplitContainer.TabIndex = 0;
        notesSplitContainer.Panel1.Controls.Add(notesListBox); notesSplitContainer.Panel1.Controls.Add(toolbarPanel);
        notesSplitContainer.Panel2.Controls.Add(editorPanel);
        toolbarPanel.Dock = DockStyle.Top; toolbarPanel.Height = 154; toolbarPanel.Padding = new Padding(10); toolbarPanel.Controls.Add(statusLabel); toolbarPanel.Controls.Add(favoriteCheckBox); toolbarPanel.Controls.Add(pinnedCheckBox); toolbarPanel.Controls.Add(exportButton); toolbarPanel.Controls.Add(deleteButton); toolbarPanel.Controls.Add(saveButton); toolbarPanel.Controls.Add(newButton); toolbarPanel.Controls.Add(subjectComboBox); toolbarPanel.Controls.Add(searchTextBox);
        searchTextBox.Dock = DockStyle.Top; searchTextBox.PlaceholderText = "Search notes..."; searchTextBox.TextChanged += searchTextBox_TextChanged;
        subjectComboBox.Dock = DockStyle.Top; subjectComboBox.DropDownStyle = ComboBoxStyle.DropDownList; subjectComboBox.Items.Add("All subjects"); subjectComboBox.SelectedIndex = 0; subjectComboBox.SelectedIndexChanged += subjectComboBox_SelectedIndexChanged;
        newButton.Text = "New"; newButton.Click += newButton_Click; saveButton.Text = "Save"; saveButton.Click += saveButton_Click; deleteButton.Text = "Delete"; deleteButton.Click += deleteButton_Click; exportButton.Text = "Export"; exportButton.Click += exportButton_Click;
        pinnedCheckBox.Text = "Pinned"; pinnedCheckBox.AutoSize = true; pinnedCheckBox.CheckedChanged += noteFlag_CheckedChanged; favoriteCheckBox.Text = "Favorite"; favoriteCheckBox.AutoSize = true; favoriteCheckBox.CheckedChanged += noteFlag_CheckedChanged;
        statusLabel.Dock = DockStyle.Bottom; statusLabel.Text = "Ready"; statusLabel.AutoSize = false; statusLabel.Height = 22;
        notesListBox.Dock = DockStyle.Fill; notesListBox.DisplayMember = "Text"; notesListBox.DrawMode = DrawMode.OwnerDrawFixed; notesListBox.ItemHeight = 76; notesListBox.DrawItem += notesListBox_DrawItem; notesListBox.SelectedIndexChanged += notesListBox_SelectedIndexChanged;
        editorPanel.Dock = DockStyle.Fill; editorPanel.Padding = new Padding(16); editorPanel.Controls.Add(contentRichTextBox); editorPanel.Controls.Add(formattingToolStrip); editorPanel.Controls.Add(subjectTextBox); editorPanel.Controls.Add(subjectLabel); editorPanel.Controls.Add(titleTextBox); editorPanel.Controls.Add(titleLabel);
        titleLabel.Text = "Title"; titleLabel.Dock = DockStyle.Top; titleLabel.Height = 22; titleTextBox.Dock = DockStyle.Top; titleTextBox.Height = 28; titleTextBox.TextChanged += editorField_TextChanged;
        subjectLabel.Text = "Subject"; subjectLabel.Dock = DockStyle.Top; subjectLabel.Height = 22; subjectTextBox.Dock = DockStyle.Top; subjectTextBox.Height = 28; subjectTextBox.TextChanged += editorField_TextChanged;
        formattingToolStrip.Dock = DockStyle.Top; boldToolStripButton.Text = "Bold"; italicToolStripButton.Text = "Italic"; underlineToolStripButton.Text = "Underline"; formattingToolStrip.Items.AddRange(new ToolStripItem[] { boldToolStripButton, italicToolStripButton, underlineToolStripButton }); boldToolStripButton.Click += formattingButton_Click; italicToolStripButton.Click += formattingButton_Click; underlineToolStripButton.Click += formattingButton_Click;
        contentRichTextBox.Dock = DockStyle.Fill; contentRichTextBox.DetectUrls = true; contentRichTextBox.HideSelection = false; contentRichTextBox.TextChanged += editorField_TextChanged;
        autosaveTimer.Interval = 1500; autosaveTimer.Tick += autosaveTimer_Tick;
        AutoScaleDimensions = new SizeF(7F, 15F); AutoScaleMode = AutoScaleMode.Font; ClientSize = new Size(1100, 700); Controls.Add(notesSplitContainer); Name = "NotesForm"; StartPosition = FormStartPosition.CenterParent; Text = "Notes"; Load += NotesForm_Load; FormClosing += NotesForm_FormClosing;
        editorPanel.ResumeLayout(false); editorPanel.PerformLayout(); toolbarPanel.ResumeLayout(false); toolbarPanel.PerformLayout(); notesSplitContainer.Panel1.ResumeLayout(false); notesSplitContainer.Panel2.ResumeLayout(false); ((System.ComponentModel.ISupportInitialize)notesSplitContainer).EndInit(); notesSplitContainer.ResumeLayout(false); ResumeLayout(false);
    }
}
