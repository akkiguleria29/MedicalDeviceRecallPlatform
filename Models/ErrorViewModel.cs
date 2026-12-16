namespace MedicalDeviceRecallPlatform.Models
{
    // Data shown on the friendly error page
    public class ErrorViewModel
    {
        public string? RequestId { get; set; }

        public bool ShowRequestId => !string.IsNullOrEmpty(RequestId);
    }
}
