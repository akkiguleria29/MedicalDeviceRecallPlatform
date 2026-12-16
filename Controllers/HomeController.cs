using System.Diagnostics;
using MedicalDeviceRecallPlatform.Data;
using MedicalDeviceRecallPlatform.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MedicalDeviceRecallPlatform.Controllers
{
    // Dashboard: sends each user to the right starting page
    public class HomeController : Controller
    {
        private readonly AppDbContext _context;

        public HomeController(AppDbContext context)
        {
            _context = context;
        }

        [Authorize]
        public async Task<IActionResult> Index()
        {
            if (User.IsInRole(UserRoles.Customer))
            {
                return RedirectToAction("Index", "SharedFindings");
            }

            ViewBag.NoticeCount = await _context.Notices.CountAsync();
            ViewBag.ReviewCount = await _context.RiskReviews.CountAsync();
            ViewBag.SharedCount = await _context.ReviewShares.Select(share => share.RiskReviewId).Distinct().CountAsync();
            ViewBag.OpenClass1Count = await _context.Notices.CountAsync(n => n.RecallClass == 1 && n.TerminationDate == null);
            var recentReviews = await _context.RiskReviews
                .Include(review => review.ReviewNotices)
                .OrderByDescending(review => review.CreatedAt)
                .Take(5)
                .ToListAsync();
            return View(recentReviews);
        }

        [AllowAnonymous]
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
