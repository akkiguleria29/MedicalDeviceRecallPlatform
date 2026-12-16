using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MedicalDeviceRecallPlatform.Models
{
    // A medical device recall notice imported from the provided FDA dataset
    public class Notice
    {
        public int Id { get; set; }

        [StringLength(10), Display(Name = "Product code")]
        public string ProductCode { get; set; } = string.Empty;

        [StringLength(100), Display(Name = "Device category")]
        public string ProductCodeName { get; set; } = string.Empty;

        [StringLength(20), Display(Name = "Regulation number")]
        public string RegulationNumber { get; set; } = string.Empty;

        [StringLength(20), Display(Name = "Recall number")]
        public string RecallNumber { get; set; } = string.Empty;

        [Display(Name = "Product description")]
        public string ProductDescription { get; set; } = string.Empty;

        [StringLength(150), Display(Name = "Trade name")]
        public string TradeName { get; set; } = string.Empty;

        // FDA recall class: 1 = most serious, 3 = least serious
        [Range(1, 3), Display(Name = "Recall class")]
        public int RecallClass { get; set; }

        [DataType(DataType.Date), Display(Name = "Classified")]
        public DateTime? ClassificationDate { get; set; }

        [DataType(DataType.Date), Display(Name = "Posted")]
        public DateTime? PostedDate { get; set; }

        [DataType(DataType.Date), Display(Name = "Terminated")]
        public DateTime? TerminationDate { get; set; }

        [StringLength(20), Display(Name = "FEI number")]
        public string FeiNumber { get; set; } = string.Empty;

        [StringLength(100), Display(Name = "Firm")]
        public string FirmName { get; set; } = string.Empty;

        [Display(Name = "Recall reason")]
        public string RecallReason { get; set; } = string.Empty;

        public ICollection<ReviewNotice> ReviewNotices { get; set; } = new List<ReviewNotice>();

        // Name shown in lists: trade name if available, otherwise the device category
        [NotMapped]
        public string DisplayName => string.IsNullOrWhiteSpace(TradeName) ? ProductCodeName : TradeName;

        // A recall without a termination date is still open
        [NotMapped]
        public bool IsOpen => TerminationDate == null;
    }
}
