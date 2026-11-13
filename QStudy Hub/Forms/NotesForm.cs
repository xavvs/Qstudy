using QStudy_Hub.Models;
using QStudy_Hub.Services;
using QStudy_Hub.Utilities;

namespace QStudy_Hub.Forms;

public partial class NotesForm : Form
{
    private readonly NoteService service = new();
    private IReadOnlyList<Note> notes = Array.Empty<Note>();
    private bool loading;
    private bool dirty;
    private int selectedNoteId;
    private string? loadedRtf;

    public NotesForm()
    {
        InitializeComponent();
    }

    private int UserId => SessionManager.RequireUserId();

    private async void NotesForm_Load(object? sender, EventArgs e)
    {
        try { await ReloadAsync(); } catch (Exception exception) { ShowError(exception); }
    }

    private async Task ReloadAsync()
    {
        loading = true;
        notes = await service.SearchAsync(UserId, searchTextBox.Text.Trim(), subjectComboBox.SelectedIndex <= 0 ? null : subjectComboBox.Text);
        notesListBox.Items.Clear();
        foreach (var note in notes) notesListBox.Items.Add(new NoteListItem(note));
        if (selectedNoteId != 0) SelectNote(selectedNoteId); else ClearEditor();
        loading = false;
        UpdateSubjectFilter();
    }

    private void UpdateSubjectFilter()
    {
        var selected = subjectComboBox.Text;
        var subjects = notes.Select(note => note.Subject).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(value => value).ToArray();
        subjectComboBox.Items.Clear(); subjectComboBox.Items.Add("All subjects"); subjectComboBox.Items.AddRange(subjects);
        subjectComboBox.SelectedItem = subjects.Contains(selected, StringComparer.OrdinalIgnoreCase) ? selected : "All subjects";
    }

    private void SelectNote(int id)
    {
        var note = notes.FirstOrDefault(item => item.NoteId == id);
        if (note is null) { ClearEditor(); return; }
        loading = true; selectedNoteId = note.NoteId; titleTextBox.Text = note.Title; subjectTextBox.Text = note.Subject; contentRichTextBox.Text = note.Content; pinnedCheckBox.Checked = note.IsPinned; favoriteCheckBox.Checked = note.IsFavorite; loadedRtf = contentRichTextBox.Rtf; dirty = false; statusLabel.Text = $"Updated {note.UpdatedAt:g}"; loading = false;
    }

    private void ClearEditor()
    {
        loading = true; selectedNoteId = 0; titleTextBox.Clear(); subjectTextBox.Clear(); contentRichTextBox.Clear(); pinnedCheckBox.Checked = false; favoriteCheckBox.Checked = false; loadedRtf = contentRichTextBox.Rtf; dirty = false; statusLabel.Text = "New note"; loading = false;
    }

    private async void saveButton_Click(object? sender, EventArgs e) => await SaveAsync();
    private async void autosaveTimer_Tick(object? sender, EventArgs e) { autosaveTimer.Stop(); if (dirty && selectedNoteId != 0) await SaveAsync(true); }
    private async void newButton_Click(object? sender, EventArgs e) { if (!await ConfirmSaveAsync()) return; ClearEditor(); notesListBox.ClearSelected(); }
    private async void deleteButton_Click(object? sender, EventArgs e)
    {
        if (selectedNoteId == 0) return;
        if (MessageBox.Show("Delete this note?", "Notes", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
        try { await service.DeleteAsync(UserId, selectedNoteId); selectedNoteId = 0; await ReloadAsync(); } catch (Exception exception) { ShowError(exception); }
    }
    private async void exportButton_Click(object? sender, EventArgs e)
    {
        if (string.IsNullOrWhiteSpace(titleTextBox.Text)) return;
        try { var path = await new FileExportService().ExportTextAsPdfAsync(titleTextBox.Text, contentRichTextBox.Text); statusLabel.Text = $"Exported: {Path.GetFileName(path)}"; } catch (Exception exception) { ShowError(exception); }
    }

    private async Task SaveAsync(bool autosave = false)
    {
        if (loading) return;
        try
        {
            var title = InputValidator.Required(titleTextBox.Text, "Title", 180);
            var subject = InputValidator.Required(subjectTextBox.Text, "Subject", 120);
            var current = notes.FirstOrDefault(note => note.NoteId == selectedNoteId);
            var note = new Note(selectedNoteId, UserId, title, subject, contentRichTextBox.Text, pinnedCheckBox.Checked, favoriteCheckBox.Checked, current?.CreatedAt ?? DateTime.UtcNow, DateTime.UtcNow);
            selectedNoteId = await service.AutoSaveAsync(note); dirty = false; loadedRtf = contentRichTextBox.Rtf; statusLabel.Text = autosave ? $"Autosaved {DateTime.Now:t}" : "Saved"; await ReloadAsync(); SelectNote(selectedNoteId);
        }
        catch (Exception exception) { if (!autosave) ShowError(exception); }
    }

    private async Task<bool> ConfirmSaveAsync()
    {
        if (!dirty) return true;
        var result = MessageBox.Show("Save changes to this note?", "Notes", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);
        if (result == DialogResult.Cancel) return false;
        if (result == DialogResult.Yes) await SaveAsync();
        return true;
    }

    private async void NotesForm_FormClosing(object? sender, FormClosingEventArgs e)
    {
        if (!dirty) return;
        e.Cancel = !await ConfirmSaveAsync();
    }

    private void notesListBox_SelectedIndexChanged(object? sender, EventArgs e) { if (notesListBox.SelectedItem is NoteListItem item) SelectNote(item.Note.NoteId); }
    private void notesListBox_DrawItem(object? sender, DrawItemEventArgs e)
    {
        if (e.Index < 0 || e.Index >= notesListBox.Items.Count || notesListBox.Items[e.Index] is not NoteListItem item) return;
        e.DrawBackground();
        var selected = (e.State & DrawItemState.Selected) != 0;
        using var titleBrush = new SolidBrush(selected ? SystemColors.HighlightText : SystemColors.ControlText);
        using var mutedBrush = new SolidBrush(selected ? Color.FromArgb(225, 235, 255) : Color.DimGray);
        using var titleFont = new Font(e.Font, FontStyle.Bold);
        var note = item.Note;
        e.Graphics.DrawString($"{(note.IsPinned ? "★ " : string.Empty)}{note.Title}", titleFont, titleBrush, e.Bounds.Left + 8, e.Bounds.Top + 8);
        e.Graphics.DrawString($"{note.Subject}  ·  {note.UpdatedAt.ToLocalTime():MMM d, yyyy}", e.Font, mutedBrush, e.Bounds.Left + 8, e.Bounds.Top + 30);
        e.Graphics.DrawString(Preview(note.Content, 48), e.Font, mutedBrush, e.Bounds.Left + 8, e.Bounds.Top + 51);
        e.DrawFocusRectangle();
    }
    private static string Preview(string? content, int length) { var value = string.Join(" ", (content ?? string.Empty).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)); return value.Length <= length ? value : value[..length].TrimEnd() + "…"; }
    private async void searchTextBox_TextChanged(object? sender, EventArgs e) { if (!loading) try { await ReloadAsync(); } catch (Exception exception) { ShowError(exception); } }
    private async void subjectComboBox_SelectedIndexChanged(object? sender, EventArgs e) { if (!loading) try { await ReloadAsync(); } catch (Exception exception) { ShowError(exception); } }
    private void editorField_TextChanged(object? sender, EventArgs e) { if (loading) return; dirty = true; autosaveTimer.Stop(); autosaveTimer.Start(); statusLabel.Text = "Unsaved changes"; }
    private async void noteFlag_CheckedChanged(object? sender, EventArgs e)
    {
        if (loading || selectedNoteId == 0) return;
        try { if (sender == pinnedCheckBox) await service.TogglePinAsync(UserId, selectedNoteId, pinnedCheckBox.Checked); else await service.ToggleFavoriteAsync(UserId, selectedNoteId, favoriteCheckBox.Checked); dirty = false; await ReloadAsync(); } catch (Exception exception) { ShowError(exception); }
    }
    private void formattingButton_Click(object? sender, EventArgs e)
    {
        if (contentRichTextBox.SelectionLength == 0) return;
        var font = contentRichTextBox.SelectionFont ?? contentRichTextBox.Font;
        if (sender == boldToolStripButton) contentRichTextBox.SelectionFont = new Font(font, font.Style ^ FontStyle.Bold);
        if (sender == italicToolStripButton) contentRichTextBox.SelectionFont = new Font(font, font.Style ^ FontStyle.Italic);
        if (sender == underlineToolStripButton) contentRichTextBox.SelectionFont = new Font(font, font.Style ^ FontStyle.Underline);
    }
    private static void ShowError(Exception exception) => MessageBox.Show(exception.Message, "Notes", MessageBoxButtons.OK, MessageBoxIcon.Warning);
    private sealed record NoteListItem(Note Note) { public override string ToString() => $"{(Note.IsPinned ? "★ " : string.Empty)}{Note.Title} — {Note.Subject}"; }
}
