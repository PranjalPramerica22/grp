namespace TaskTracker.Services.Contracts;

public interface IFileStorageService
{
    Task<string?> SaveFile(IFormFile file);
    bool IsValidFile(IFormFile file);
    string GetAllowedExtensions();
}
