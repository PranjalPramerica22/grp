using System.ComponentModel.DataAnnotations;

namespace TaskTracker.Models.Requests;

public class UpdateStatusRequest
{
    [Required]
    public int TaskDetailsID { get; set; }

    [Required(ErrorMessage = "Status is required")]
    public int Status { get; set; }

    [Required(ErrorMessage = "Remarks are mandatory when updating status")]
    public string Remarks { get; set; } = string.Empty;

    public string? Document { get; set; }

    /// <summary>
    /// Required only when Status = 5 (Completed). Must be > 0.
    /// </summary>
    public decimal? ActualHours { get; set; }
}
