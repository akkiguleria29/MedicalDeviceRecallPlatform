using MedicalDeviceRecallPlatform.Models;
using Microsoft.EntityFrameworkCore;

namespace MedicalDeviceRecallPlatform.Data
{
    // Entity Framework Core database context for the platform
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }

        public DbSet<AppUser> Users => Set<AppUser>();
        public DbSet<Notice> Notices => Set<Notice>();
        public DbSet<RiskReview> RiskReviews => Set<RiskReview>();
        public DbSet<ReviewNotice> ReviewNotices => Set<ReviewNotice>();
        public DbSet<ReviewShare> ReviewShares => Set<ReviewShare>();
        public DbSet<Comment> Comments => Set<Comment>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Each email can only belong to one account
            modelBuilder.Entity<AppUser>()
                .HasIndex(user => user.Email)
                .IsUnique();

            // An employee creates many reviews; users cannot be deleted while they own reviews
            modelBuilder.Entity<RiskReview>()
                .HasOne(review => review.Employee)
                .WithMany(user => user.CreatedReviews)
                .HasForeignKey(review => review.EmployeeId)
                .OnDelete(DeleteBehavior.Restrict);

            // A notice can only be added once to the same review
            modelBuilder.Entity<ReviewNotice>()
                .HasIndex(item => new { item.RiskReviewId, item.NoticeId })
                .IsUnique();

            modelBuilder.Entity<ReviewNotice>()
                .HasOne(item => item.RiskReview)
                .WithMany(review => review.ReviewNotices)
                .HasForeignKey(item => item.RiskReviewId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<ReviewNotice>()
                .HasOne(item => item.Notice)
                .WithMany(notice => notice.ReviewNotices)
                .HasForeignKey(item => item.NoticeId)
                .OnDelete(DeleteBehavior.Restrict);

            // A review can only be shared once with the same customer
            modelBuilder.Entity<ReviewShare>()
                .HasIndex(share => new { share.RiskReviewId, share.CustomerId })
                .IsUnique();

            modelBuilder.Entity<ReviewShare>()
                .HasOne(share => share.RiskReview)
                .WithMany(review => review.Shares)
                .HasForeignKey(share => share.RiskReviewId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<ReviewShare>()
                .HasOne(share => share.Customer)
                .WithMany(user => user.SharedReviews)
                .HasForeignKey(share => share.CustomerId)
                .OnDelete(DeleteBehavior.Restrict);

            // Comments belong to a selected notice and are deleted with it
            modelBuilder.Entity<Comment>()
                .HasOne(comment => comment.ReviewNotice)
                .WithMany(item => item.Comments)
                .HasForeignKey(comment => comment.ReviewNoticeId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Comment>()
                .HasOne(comment => comment.Author)
                .WithMany()
                .HasForeignKey(comment => comment.AuthorId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
