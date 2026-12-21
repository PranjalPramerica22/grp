namespace TaskTracker.Models.ViewModels
{
    public class EmailNotificationModel
    {
        public string AssigneeName { get; set; } = "";

        public string CreatorName { get; set; } = "";

        public string ProjectName { get; set; } = "";

        public string TaskDescription { get; set; } = "";

        public string Priority { get; set; } = "";

        public string PlannedStartDate { get; set; } = "";

        public string PlannedEndDate { get; set; } = "";

        public string CompletedDate { get; set; } = "";

        public string Remarks { get; set; } = "";

        public string LinkUrl { get; set; } = "";
    }
}
