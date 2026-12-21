using TaskTracker.Services.Contracts;

namespace TaskTracker.Services.Implementations;

public class FileStorageService : IFileStorageService
{
    private readonly string _uploadPath;
    private readonly long _maxSizeBytes;
    private readonly string[] _allowedExtensions;
    private readonly IWebHostEnvironment _environment;

    public FileStorageService(IConfiguration configuration, IWebHostEnvironment environment)
    {
        _environment = environment;
        _maxSizeBytes = configuration.GetValue<long>("FileUpload:MaxSizeBytes");
        _allowedExtensions = configuration.GetValue<string>("FileUpload:AllowedExtensions")?.Split(',') ?? Array.Empty<string>();
        _uploadPath = Path.Combine(_environment.WebRootPath, "uploads");

        if (!Directory.Exists(_uploadPath))
        {
            Directory.CreateDirectory(_uploadPath);
        }
    }

    public async Task<string?> SaveFile(IFormFile file)
    {
        if (!IsValidFile(file))
            return null;

        var fileName = $"{Guid.NewGuid()}{Path.GetExtension(file.FileName)}";
        var filePath = Path.Combine(_uploadPath, fileName);

        using var stream = new FileStream(filePath, FileMode.Create);
        await file.CopyToAsync(stream);

        return $"/uploads/{fileName}";
    }

    public bool IsValidFile(IFormFile file)
    {
        if (file == null || file.Length == 0)
            return false;

        if (file.Length > _maxSizeBytes)
            return false;

        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        return _allowedExtensions.Contains(extension);
    }

    public string GetAllowedExtensions()
    {
        return string.Join(", ", _allowedExtensions);
    }
}
