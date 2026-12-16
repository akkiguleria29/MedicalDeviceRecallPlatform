using System.ComponentModel.DataAnnotations;
using MedicalDeviceRecallPlatform.Models;

namespace MedicalDeviceRecallPlatform.ViewModels
{
    // Login form
    public class LoginViewModel
    {
        [Required, EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required, DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        public string? ReturnUrl { get; set; }
    }

    // Search criteria and results for the notice search page
    public class NoticeSearchViewModel
    {
        [Display(Name = "Keywords")]
        public string? Query { get; set; }

        [Display(Name = "Recall class")]
        public int? RecallClass { get; set; }

        [Display(Name = "Device category")]
        public string? Category { get; set; }

        public string? Firm { get; set; }

        // "open", "terminated" or empty for all
        public string? Status { get; set; }

        [DataType(DataType.Date), Display(Name = "Classified from")]
        public DateTime? FromDate { get; set; }

        [DataType(DataType.Date), Display(Name = "Classified to")]
        public DateTime? ToDate { get; set; }

        public string Sort { get; set; } = "relevance";
        public int Page { get; set; } = 1;

        public int TotalCount { get; set; }
        public int TotalPages { get; set; }
        public List<Notice> Results { get; set; } = new();
        public List<string> Categories { get; set; } = new();
        public List<string> Firms { get; set; } = new();

        // Reviews the employee can add a notice to
        public List<RiskReview> Reviews { get; set; } = new();
    }

    // Notice details page, including reviews it can be added to
    public class NoticeDetailsViewModel
    {
        public Notice Notice { get; set; } = new();
        public List<RiskReview> Reviews { get; set; } = new();
        public List<RiskReview> IncludedIn { get; set; } = new();
    }

    // Create/edit form for a review
    public class ReviewFormViewModel
    {
        public int Id { get; set; }

        [Required, StringLength(150)]
        public string Title { get; set; } = string.Empty;

        [StringLength(1000)]
        public string? Description { get; set; }
    }

    // Share form: tick the customers who can see a review
    public class ShareReviewViewModel
    {
        public int ReviewId { get; set; }
        public string ReviewTitle { get; set; } = string.Empty;
        public List<CustomerOption> Customers { get; set; } = new();
    }

    public class CustomerOption
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public bool Selected { get; set; }
    }

    // Review details shared by the employee and customer views
    public class ReviewDetailsViewModel
    {
        public RiskReview Review { get; set; } = new();
        public bool CanEdit { get; set; }
    }
}
