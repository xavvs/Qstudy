namespace QStudy_Hub.Utilities;

public sealed class FileStorage
{
    private static readonly HashSet<string> ReviewerExtensions = new(StringComparer.OrdinalIgnoreCase) { ".pdf", ".docx", ".ppt", ".pptx", ".txt", ".md", ".rtf" };
    private readonly string rootPath;

    public FileStorage(string? rootPath = null)
    {
        this.rootPath = rootPath ?? Path.Combine(AppContext.BaseDirectory, "Uploads");
    }

    public async Task<(string FileName, string RelativePath)> SaveReviewerAsync(string sourcePath, CancellationToken cancellationToken = default)
    {
        if (!File.Exists(sourcePath)) throw new FileNotFoundException("The selected file was not found.", sourcePath);
        var extension = Path.GetExtension(sourcePath);
        if (!ReviewerExtensions.Contains(extension)) throw new InvalidDataException("Only PDF, DOCX, PPT, PPTX, TXT, MD, and RTF reviewer files are supported.");
        var directory = Path.Combine(rootPath, "Reviewers");
        Directory.CreateDirectory(directory);
        var fileName = $"{Guid.NewGuid():N}{extension.ToLowerInvariant()}";
        var destination = Path.Combine(directory, fileName);
        await using var source = File.OpenRead(sourcePath);
        await using var target = File.Create(destination);
        await source.CopyToAsync(target, cancellationToken);
        return (Path.GetFileName(sourcePath), Path.GetRelativePath(AppContext.BaseDirectory, destination));
    }

    public string Resolve(string relativePath) => Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, relativePath));

    public void Delete(string? relativePath)
    {
        if (string.IsNullOrWhiteSpace(relativePath)) return;
        var fullPath = Resolve(relativePath);
        if (File.Exists(fullPath)) File.Delete(fullPath);
    }
}
