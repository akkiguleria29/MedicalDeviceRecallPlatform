using MedicalDeviceRecallPlatform.Data;
using MedicalDeviceRecallPlatform.Models;
using MedicalDeviceRecallPlatform.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MedicalDeviceRecallPlatform.Controllers
{
    // Employees and customers comment on notices in a review they can access
    [Authorize]
    public class CommentsController : Controller
    {
        private const int MaxCommentLength = 1000;

        private readonly AppDbContext _context;
        private readonly IReviewAccessService _accessService;

        public CommentsController(AppDbContext context, IReviewAccessService accessService)
        {
            _context = context;
            _accessService = accessService;
        }

        // POST: /Comments/Add
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Add(int reviewNoticeId, string? text)
        {
            var item = await _context.ReviewNotices.FindAsync(reviewNoticeId);
            if (item == null)
            {
                return NotFound();
            }
            if (!await _accessService.CanViewReviewAsync(User, item.RiskReviewId))
            {
                return Forbid();
            }

            if (string.IsNullOrWhiteSpace(text))
            {
                TempData["Error"] = "A comment cannot be empty.";
            }
            else if (text.Length > MaxCommentLength)
            {
                TempData["Error"] = $"Comments can be at most {MaxCommentLength} characters.";
            }
            else
            {
                _context.Comments.Add(new Comment
                {
                    ReviewNoticeId = reviewNoticeId,
                    AuthorId = _accessService.GetUserId(User),
                    Text = text.Trim()
                });
                await _context.SaveChangesAsync();
                TempData["Message"] = "Comment added.";
            }

            return RedirectToReview(item.RiskReviewId);
        }

        // POST: /Comments/Delete/5 - users can only delete their own comments
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var comment = await _context.Comments
                .Include(item => item.ReviewNotice)
                .FirstOrDefaultAsync(item => item.Id == id);
            if (comment == null)
            {
                return NotFound();
            }
            if (comment.AuthorId != _accessService.GetUserId(User))
            {
                return Forbid();
            }

            var reviewId = comment.ReviewNotice!.RiskReviewId;
            _context.Comments.Remove(comment);
            await _context.SaveChangesAsync();
            TempData["Message"] = "Comment deleted.";
            return RedirectToReview(reviewId);
        }

        private IActionResult RedirectToReview(int reviewId) =>
            User.IsInRole(UserRoles.Employee)
                ? RedirectToAction("Details", "Reviews", new { id = reviewId })
                : RedirectToAction("Details", "SharedFindings", new { id = reviewId });
    }
}
