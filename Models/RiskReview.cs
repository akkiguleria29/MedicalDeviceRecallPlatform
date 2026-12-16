using System.ComponentModel.DataAnnotations;

namespace MedicalDeviceRecallPlatform.Models
{
    // A risk analysis/review created by an employee to collect relevant notices
    public class RiskReview
    {
        public int Id { get; set; }

        [Required, StringLength(150)]
        public string Title { get; set; } = string.Empty;

        [StringLength(1000)]
        public string Description { get; set; } = string.Empty;

        [Display(Name = "Created")]
        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public int EmployeeId { get; set; }
        public AppUser? Employee { get; set; }

        public ICollection<ReviewNotice> ReviewNotices { get; set; } = new List<ReviewNotice>();
        public ICollection<ReviewShare> Shares { get; set; } = new List<ReviewShare>();
    }

    // Link between a review and a selected notice, with the employee's findings
    public class ReviewNotice
    {
        public int Id { get; set; }

        public int RiskReviewId { get; set; }
        public RiskReview? RiskReview { get; set; }

        public int NoticeId { get; set; }
        public Notice? Notice { get; set; }

        [Required, StringLength(20)]
        public string Relevance { get; set; } = "Medium";

        public DateTime AddedAt { get; set; } = DateTime.Now;

        public ICollection<Comment> Comments { get; set; } = new List<Comment>();
    }

    // Records that a review has been shared with a customer
    public class ReviewShare
    {
        public int Id { get; set; }

        public int RiskReviewId { get; set; }
        public RiskReview? RiskReview { get; set; }

        public int CustomerId { get; set; }
        public AppUser? Customer { get; set; }

        public DateTime SharedAt { get; set; } = DateTime.Now;
    }

    // A comment on a selected notice, written by an employee or a customer
    public class Comment
    {
        public int Id { get; set; }

        public int ReviewNoticeId { get; set; }
        public ReviewNotice? ReviewNotice { get; set; }

        public int AuthorId { get; set; }
        public AppUser? Author { get; set; }

        [Required, StringLength(1000)]
        public string Text { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }
}
