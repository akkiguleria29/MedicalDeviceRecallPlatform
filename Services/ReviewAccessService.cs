using System.Security.Claims;
using MedicalDeviceRecallPlatform.Data;
using MedicalDeviceRecallPlatform.Models;
using Microsoft.EntityFrameworkCore;

namespace MedicalDeviceRecallPlatform.Services
{
    public interface IReviewAccessService
    {
        int GetUserId(ClaimsPrincipal user);
        Task<bool> CanViewReviewAsync(ClaimsPrincipal user, int reviewId);
    }

    // Central place for permission rules: employees see all reviews, customers only shared ones
    public class ReviewAccessService : IReviewAccessService
    {
        private readonly AppDbContext _context;

        public ReviewAccessService(AppDbContext context)
        {
            _context = context;
        }

        public int GetUserId(ClaimsPrincipal user) =>
            int.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;

        public async Task<bool> CanViewReviewAsync(ClaimsPrincipal user, int reviewId)
        {
            if (user.IsInRole(UserRoles.Employee))
            {
                return await _context.RiskReviews.AnyAsync(review => review.Id == reviewId);
            }

            var userId = GetUserId(user);
            return await _context.ReviewShares.AnyAsync(share =>
                share.RiskReviewId == reviewId && share.CustomerId == userId);
        }
    }
}
