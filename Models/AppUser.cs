using System.ComponentModel.DataAnnotations;

namespace MedicalDeviceRecallPlatform.Models
{
    // Roles supported by the platform
    public static class UserRoles
    {
        public const string Employee = "Employee";
        public const string Customer = "Customer";
    }

    // A person who can log in: either a company employee or a customer
    public class AppUser
    {
        public int Id { get; set; }

        [Required, EmailAddress, StringLength(100)]
        public string Email { get; set; } = string.Empty;

        [Required, StringLength(100)]
        public string FullName { get; set; } = string.Empty;

        [Required]
        public string PasswordHash { get; set; } = string.Empty;

        [Required, StringLength(20)]
        public string Role { get; set; } = UserRoles.Customer;

        // Reviews created by an employee
        public ICollection<RiskReview> CreatedReviews { get; set; } = new List<RiskReview>();

        // Reviews shared with a customer
        public ICollection<ReviewShare> SharedReviews { get; set; } = new List<ReviewShare>();
    }
}
