using MedicalDeviceRecallPlatform.Data;
using MedicalDeviceRecallPlatform.Models;
using MedicalDeviceRecallPlatform.Services;
using MedicalDeviceRecallPlatform.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MedicalDeviceRecallPlatform.Controllers
{
    // Employees search and view safety and recall notices
    [Authorize(Roles = UserRoles.Employee)]
    public class NoticesController : Controller
    {
        private readonly AppDbContext _context;
        private readonly INoticeSearchService _searchService;

        public NoticesController(AppDbContext context, INoticeSearchService searchService)
        {
            _context = context;
            _searchService = searchService;
        }

        // GET: /Notices?Query=tracheostomy&RecallClass=1
        public async Task<IActionResult> Index(NoticeSearchViewModel criteria)
        {
            if (criteria.FromDate.HasValue && criteria.ToDate.HasValue && criteria.FromDate > criteria.ToDate)
            {
                ModelState.AddModelError(nameof(criteria.FromDate), "The 'From' date must be before the 'To' date.");
                criteria.ToDate = null;
            }

            var model = await _searchService.SearchAsync(criteria);
            model.Reviews = await _context.RiskReviews.OrderBy(review => review.Title).ToListAsync();
            return View(model);
        }

        // GET: /Notices/Details/5
        public async Task<IActionResult> Details(int id)
        {
            var notice = await _context.Notices.FirstOrDefaultAsync(item => item.Id == id);
            if (notice == null)
            {
                return NotFound();
            }

            var model = new NoticeDetailsViewModel
            {
                Notice = notice,
                Reviews = await _context.RiskReviews.OrderBy(review => review.Title).ToListAsync(),
                IncludedIn = await _context.ReviewNotices
                    .Where(item => item.NoticeId == id)
                    .Select(item => item.RiskReview!)
                    .ToListAsync()
            };
            return View(model);
        }
    }
}
