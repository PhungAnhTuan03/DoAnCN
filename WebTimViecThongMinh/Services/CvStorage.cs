namespace WebTimViecThongMinh.Services;

public sealed class CvStorage(IWebHostEnvironment environment, IConfiguration configuration)
{
    private readonly string directory = Path.Combine(environment.ContentRootPath,
        configuration["CvDirectory"] ?? "App_Data/Cv");

    public async Task<string> SaveAsync(IFormFile file)
    {
        Directory.CreateDirectory(directory);
        var name = Guid.NewGuid() + ".pdf";
        var path = Path.Combine(directory, name);
        try
        {
            await using var stream = new FileStream(path, FileMode.CreateNew);
            await file.CopyToAsync(stream);
            return name;
        }
        catch
        {
            File.Delete(path);
            throw;
        }
    }

    public void RemoveUpload(string name) => File.Delete(Path.Combine(directory, name));

    public string? Find(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        var legacy = value.StartsWith("/cv/", StringComparison.OrdinalIgnoreCase);
        var name = legacy ? value[4..] : value;
        if (name != Path.GetFileName(name) || !name.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase)
            || !Guid.TryParseExact(name[..^4], "D", out _)) return null;
        var path = Path.Combine(legacy ? Path.Combine(environment.WebRootPath, "cv") : directory, name);
        return File.Exists(path) ? path : null;
    }
}
