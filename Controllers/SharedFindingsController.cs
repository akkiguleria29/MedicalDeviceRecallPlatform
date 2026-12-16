using MedicalDeviceRecallPlatform.Data;
using MedicalDeviceRecallPlatform.Models;
using MedicalDeviceRecallPlatform.Services;
using MedicalDeviceRecallPlatform.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MedicalDeviceRecallPlatform.Controllers
{
    // Customers view the findings that employees have shared with them
    [Authorize(Roles = UserRoles.Customer)]
    public class SharedFindingsController : Controller
    {
        private readonly AppDbContext _context;
        private readonly IReviewAccessService _accessService;

        public SharedFindingsController(AppDbContext context, IReviewAccessService accessService)
        {
            _context = context;
            _accessService = accessService;
        }

        // GET: /SharedFindings
        public async Task<IActionResult> Index()
        {
            var customerId = _accessService.GetUserId(User);
            var reviews = await _context.RiskReviews
                .Where(review => review.Shares.Any(share => share.CustomerId == customerId))
                .Include(review => review.Employee)
                .Include(review => review.ReviewNotices)
                .Include(review => review.Shares)
                .OrderByDescending(review => review.CreatedAt)
                .ToListAsync();
            return View(reviews);
        }

        // GET: /SharedFindings/Details/5
        public async Task<IActionResult> Details(int id)
        {
            if (!await _accessService.CanViewReviewAsync(User, id))
            {
                return Forbid();
            }

            var review = await _context.RiskReviews
                .Include(item => item.Employee)
                .Include(item => item.ReviewNotices).ThenInclude(entry => entry.Notice)
                .Include(item => item.ReviewNotices).ThenInclude(entry => entry.Comments).ThenInclude(comment => comment.Author)
                .AsSplitQuery()
                .FirstOrDefaultAsync(item => item.Id == id);
            if (review == null)
            {
                return NotFound();
            }
            return View(new ReviewDetailsViewModel { Review = review, CanEdit = false });
        }
    }
}
