using System.ComponentModel.DataAnnotations;

namespace TaskTracker.Models.Requests;

public class FinalCompleteRequest
{
    [Required]
    public int TaskMasterID { get; set; }
}
