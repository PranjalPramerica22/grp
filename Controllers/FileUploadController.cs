using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskTracker.Services.Contracts;

namespace TaskTracker.Controllers;

//[Authorize]
public class FileUploadController : Controller
{
    private readonly IFileStorageService _fileStorageService;

    public FileUploadController(IFileStorageService fileStorageService)
    {
        _fileStorageService = fileStorageService;
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Upload(IFormFile file)
    {
        if (file == null || file.Length == 0)
            return Json(new { success = false, message = "No file selected." });

        if (!_fileStorageService.IsValidFile(file))
            return Json(new { success = false, message = $"Invalid file. Allowed: {_fileStorageService.GetAllowedExtensions()}, Max: 10MB" });

        var filePath = await _fileStorageService.SaveFile(file);
        if (filePath == null)
            return Json(new { success = false, message = "Error saving file." });

        return Json(new { success = true, filePath });
    }
}
