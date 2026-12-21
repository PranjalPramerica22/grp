namespace TaskTracker.Models.ViewModels;

public class LoginPageModel
{
    public string? LanID { get; set; }
    public string? Password { get; set; }
    public string? ErrorMessage { get; set; }
    public string? CurrentMachineLanID { get; set; }
}
