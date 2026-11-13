namespace QStudy_Hub.Utilities;

public static class AuthenticationUi
{
    public static readonly Color PageBackground = Color.FromArgb(245, 247, 252);
    public static readonly Color Navy = Color.FromArgb(27, 42, 74);
    public static readonly Color Blue = Color.FromArgb(37, 99, 235);
    public static readonly Color Muted = Color.FromArgb(100, 116, 139);

    public static void StyleInput(TextBox input, Panel underline)
    {
        input.Font = new Font("Segoe UI", 10);
        input.ForeColor = Navy;
        input.BackColor = Color.White;
        input.BorderStyle = BorderStyle.None;
        input.Enter += (_, _) => underline.BackColor = Blue;
        input.Leave += (_, _) => underline.BackColor = Color.FromArgb(148, 163, 184);
    }

    public static void StylePrimaryButton(Button button)
    {
        button.BackColor = Blue;
        button.ForeColor = Color.White;
        button.FlatStyle = FlatStyle.Flat;
        button.FlatAppearance.BorderSize = 0;
        button.FlatAppearance.MouseOverBackColor = Color.FromArgb(29, 78, 216);
        button.FlatAppearance.MouseDownBackColor = Color.FromArgb(30, 64, 175);
        button.Cursor = Cursors.Hand;
        button.Font = new Font("Segoe UI", 10, FontStyle.Bold);
    }

    public static void StyleLinkButton(Button button)
    {
        button.FlatStyle = FlatStyle.Flat;
        button.FlatAppearance.BorderSize = 0;
        button.FlatAppearance.MouseOverBackColor = Color.FromArgb(226, 232, 240);
        button.ForeColor = Blue;
        button.Cursor = Cursors.Hand;
        button.Font = new Font("Segoe UI", 9, FontStyle.Underline);
    }
}
