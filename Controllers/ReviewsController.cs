using MedicalDeviceRecallPlatform.Data;
using MedicalDeviceRecallPlatform.Models;
using MedicalDeviceRecallPlatform.Services;
using MedicalDeviceRecallPlatform.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MedicalDeviceRecallPlatform.Controllers
{
    // Employees create risk reviews, add notices with findings and share them with customers
    [Authorize(Roles = UserRoles.Employee)]
    public class ReviewsController : Controller
    {
        private static readonly string[] RelevanceLevels = { "High", "Medium", "Low" };

        private readonly AppDbContext _context;
        private readonly IReviewAccessService _accessService;
        private readonly ILogger<ReviewsController> _logger;

        public ReviewsController(AppDbContext context, IReviewAccessService accessService, ILogger<ReviewsController> logger)
        {
            _context = context;
            _accessService = accessService;
            _logger = logger;
        }

        // GET: /Reviews
        public async Task<IActionResult> Index()
        {
            var reviews = await _context.RiskReviews
                .Include(review => review.Employee)
                .Include(review => review.ReviewNotices)
                .Include(review => review.Shares)
                .OrderByDescending(review => review.CreatedAt)
                .ToListAsync();
            return View(reviews);
        }

        // GET: /Reviews/Details/5
        public async Task<IActionResult> Details(int id)
        {
            var review = await LoadReviewAsync(id);
            if (review == null)
            {
                return NotFound();
            }
            return View(new ReviewDetailsViewModel { Review = review, CanEdit = true });
        }

        // GET: /Reviews/Create
        public IActionResult Create()
        {
            return View(new ReviewFormViewModel());
        }

        // POST: /Reviews/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ReviewFormViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var review = new RiskReview
            {
                Title = model.Title.Trim(),
                Description = model.Description?.Trim() ?? string.Empty,
                EmployeeId = _accessService.GetUserId(User)
            };

            try
            {
                _context.RiskReviews.Add(review);
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException exception)
            {
                _logger.LogError(exception, "Could not create review");
                ModelState.AddModelError(string.Empty, "The review could not be saved. Please try again.");
                return View(model);
            }

            TempData["Message"] = "Review created. Now search for notices to add.";
            return RedirectToAction(nameof(Details), new { id = review.Id });
        }

        // GET: /Reviews/Edit/5
        public async Task<IActionResult> Edit(int id)
        {
            var review = await _context.RiskReviews.FindAsync(id);
            if (review == null)
            {
                return NotFound();
            }
            return View(new ReviewFormViewModel { Id = review.Id, Title = review.Title, Description = review.Description });
        }

        // POST: /Reviews/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, ReviewFormViewModel model)
        {
            if (id != model.Id)
            {
                return BadRequest();
            }
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var review = await _context.RiskReviews.FindAsync(id);
            if (review == null)
            {
                return NotFound();
            }

            review.Title = model.Title.Trim();
            review.Description = model.Description?.Trim() ?? string.Empty;

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException exception)
            {
                _logger.LogError(exception, "Could not update review {ReviewId}", id);
                ModelState.AddModelError(string.Empty, "The changes could not be saved. Please try again.");
                return View(model);
            }

            TempData["Message"] = "Review updated.";
            return RedirectToAction(nameof(Details), new { id });
        }

        // GET: /Reviews/Delete/5
        public async Task<IActionResult> Delete(int id)
        {
            var review = await _context.RiskReviews
                .Include(item => item.ReviewNotices)
                .FirstOrDefaultAsync(item => item.Id == id);
            if (review == null)
            {
                return NotFound();
            }
            return View(review);
        }

        // POST: /Reviews/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var review = await _context.RiskReviews.FindAsync(id);
            if (review != null)
            {
                _context.RiskReviews.Remove(review);
                await _context.SaveChangesAsync();
                TempData["Message"] = "Review deleted.";
            }
            return RedirectToAction(nameof(Index));
        }

        // POST: add a notice to a review with a relevance rating and an optional first comment
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddNotice(int reviewId, int noticeId, string? relevance, string? comment, string? returnUrl)
        {
            var reviewExists = await _context.RiskReviews.AnyAsync(review => review.Id == reviewId);
            var noticeExists = await _context.Notices.AnyAsync(notice => notice.Id == noticeId);
            if (!reviewExists || !noticeExists)
            {
                TempData["Error"] = "Please choose a valid review and notice.";
                return RedirectToLocal(returnUrl, reviewId);
            }

            var alreadyAdded = await _context.ReviewNotices
                .AnyAsync(item => item.RiskReviewId == reviewId && item.NoticeId == noticeId);
            if (alreadyAdded)
            {
                TempData["Error"] = "This notice is already in the selected review.";
                return RedirectToLocal(returnUrl, reviewId);
            }

            var item = new ReviewNotice
            {
                RiskReviewId = reviewId,
                NoticeId = noticeId,
                Relevance = relevance != null && RelevanceLevels.Contains(relevance) ? relevance : "Medium"
            };
            if (!string.IsNullOrWhiteSpace(comment))
            {
                item.Comments.Add(new Comment { AuthorId = _accessService.GetUserId(User), Text = comment.Trim() });
            }

            try
            {
                _context.ReviewNotices.Add(item);
                await _context.SaveChangesAsync();
                TempData["Message"] = "Notice added to the review.";
            }
            catch (DbUpdateException exception)
            {
                _logger.LogError(exception, "Could not add notice {NoticeId} to review {ReviewId}", noticeId, reviewId);
                TempData["Error"] = "The notice could not be added. Please try again.";
            }

            return RedirectToLocal(returnUrl, reviewId);
        }

        // POST: change how relevant a selected notice is
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateRelevance(int id, string? relevance)
        {
            var item = await _context.ReviewNotices.FindAsync(id);
            if (item == null)
            {
                return NotFound();
            }
            if (relevance != null && RelevanceLevels.Contains(relevance))
            {
                item.Relevance = relevance;
                await _context.SaveChangesAsync();
                TempData["Message"] = "Relevance updated.";
            }
            return RedirectToAction(nameof(Details), new { id = item.RiskReviewId });
        }

        // POST: remove a notice (and its comments) from a review
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RemoveNotice(int id)
        {
            var item = await _context.ReviewNotices.FindAsync(id);
            if (item == null)
            {
                return NotFound();
            }
            var reviewId = item.RiskReviewId;
            _context.ReviewNotices.Remove(item);
            await _context.SaveChangesAsync();
            TempData["Message"] = "Notice removed from the review.";
            return RedirectToAction(nameof(Details), new { id = reviewId });
        }

        // GET: /Reviews/Share/5
        public async Task<IActionResult> Share(int id)
        {
            var review = await _context.RiskReviews
                .Include(item => item.Shares)
                .FirstOrDefaultAsync(item => item.Id == id);
            if (review == null)
            {
                return NotFound();
            }

            var customers = await _context.Users
                .Where(user => user.Role == UserRoles.Customer)
                .OrderBy(user => user.FullName)
                .ToListAsync();

            var model = new ShareReviewViewModel
            {
                ReviewId = review.Id,
                ReviewTitle = review.Title,
                Customers = customers.Select(customer => new CustomerOption
                {
                    Id = customer.Id,
                    Name = customer.FullName,
                    Email = customer.Email,
                    Selected = review.Shares.Any(share => share.CustomerId == customer.Id)
                }).ToList()
            };
            return View(model);
        }

        // POST: /Reviews/Share/5 - replaces the list of customers who can see the review
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Share(int id, List<int> selectedCustomerIds)
        {
            var review = await _context.RiskReviews
                .Include(item => item.Shares)
                .FirstOrDefaultAsync(item => item.Id == id);
            if (review == null)
            {
                return NotFound();
            }

            var validCustomerIds = await _context.Users
                .Where(user => user.Role == UserRoles.Customer && selectedCustomerIds.Contains(user.Id))
                .Select(user => user.Id)
                .ToListAsync();

            // Remove shares that were unticked, add new ones
            var toRemove = review.Shares.Where(share => !validCustomerIds.Contains(share.CustomerId)).ToList();
            _context.ReviewShares.RemoveRange(toRemove);
            foreach (var customerId in validCustomerIds.Where(customerId => review.Shares.All(share => share.CustomerId != customerId)))
            {
                review.Shares.Add(new ReviewShare { CustomerId = customerId });
            }

            await _context.SaveChangesAsync();
            TempData["Message"] = validCustomerIds.Count == 0
                ? "The review is no longer shared with any customer."
                : $"Review shared with {validCustomerIds.Count} customer(s).";
            return RedirectToAction(nameof(Details), new { id });
        }

        // GET: /Reviews/Report/5 - printable summary of the findings (nice-to-have requirement)
        public async Task<IActionResult> Report(int id)
        {
            var review = await LoadReviewAsync(id);
            if (review == null)
            {
                return NotFound();
            }
            return View(review);
        }

        // Loads a review with its notices, comments, authors and shares
        private async Task<RiskReview?> LoadReviewAsync(int id) =>
            await _context.RiskReviews
                .Include(review => review.Employee)
                .Include(review => review.Shares).ThenInclude(share => share.Customer)
                .Include(review => review.ReviewNotices).ThenInclude(item => item.Notice)
                .Include(review => review.ReviewNotices).ThenInclude(item => item.Comments).ThenInclude(comment => comment.Author)
                .AsSplitQuery()
                .FirstOrDefaultAsync(review => review.Id == id);

        private IActionResult RedirectToLocal(string? returnUrl, int reviewId)
        {
            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }
            return RedirectToAction(nameof(Details), new { id = reviewId });
        }
    }
}
