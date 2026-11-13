namespace QStudy_Hub.Utilities;

public static class Branding
{
    private const string LogoFileName = "qstudylogo1.png";

    public static Image? LoadLogo()
    {
        var path = Path.Combine(AppContext.BaseDirectory, LogoFileName);
        if (!File.Exists(path)) return null;
        using var source = Image.FromFile(path);
        return new Bitmap(source);
    }

    public static void ApplyLogo(PictureBox pictureBox, Size size)
    {
        pictureBox.Image?.Dispose();
        pictureBox.Image = LoadLogo();
        pictureBox.Size = size;
        pictureBox.SizeMode = PictureBoxSizeMode.Zoom;
        pictureBox.BackColor = Color.Transparent;
    }
}
