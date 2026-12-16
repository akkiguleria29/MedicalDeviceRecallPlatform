using MedicalDeviceRecallPlatform.Data;
using MedicalDeviceRecallPlatform.Models;
using MedicalDeviceRecallPlatform.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace MedicalDeviceRecallPlatform.Services
{
    public interface INoticeSearchService
    {
        Task<NoticeSearchViewModel> SearchAsync(NoticeSearchViewModel criteria);
    }

    // Filters notices and ranks them by how well they match the search words ("smarter search")
    public class NoticeSearchService : INoticeSearchService
    {
        private const int PageSize = 15;
        private readonly AppDbContext _context;

        public NoticeSearchService(AppDbContext context)
        {
            _context = context;
        }

        public async Task<NoticeSearchViewModel> SearchAsync(NoticeSearchViewModel criteria)
        {
            IQueryable<Notice> query = _context.Notices.AsNoTracking();

            // Exact filters are applied in the database
            if (criteria.RecallClass.HasValue)
            {
                query = query.Where(notice => notice.RecallClass == criteria.RecallClass);
            }
            if (!string.IsNullOrWhiteSpace(criteria.Category))
            {
                query = query.Where(notice => notice.ProductCodeName == criteria.Category);
            }
            if (!string.IsNullOrWhiteSpace(criteria.Firm))
            {
                query = query.Where(notice => notice.FirmName == criteria.Firm);
            }
            if (criteria.Status == "open")
            {
                query = query.Where(notice => notice.TerminationDate == null);
            }
            else if (criteria.Status == "terminated")
            {
                query = query.Where(notice => notice.TerminationDate != null);
            }
            if (criteria.FromDate.HasValue)
            {
                query = query.Where(notice => notice.ClassificationDate >= criteria.FromDate);
            }
            if (criteria.ToDate.HasValue)
            {
                query = query.Where(notice => notice.ClassificationDate <= criteria.ToDate);
            }

            var candidates = await query.ToListAsync();

            // Keyword search: every word must appear somewhere; matches in important fields score higher
            var words = SplitWords(criteria.Query);
            var scored = candidates
                .Select(notice => new { Notice = notice, Score = Score(notice, words) })
                .Where(item => words.Count == 0 || item.Score > 0)
                .ToList();

            var ordered = criteria.Sort switch
            {
                "oldest" => scored.OrderBy(item => item.Notice.ClassificationDate),
                "newest" => scored.OrderByDescending(item => item.Notice.ClassificationDate),
                "class" => scored.OrderBy(item => item.Notice.RecallClass).ThenByDescending(item => item.Notice.ClassificationDate),
                _ => words.Count > 0
                    ? scored.OrderByDescending(item => item.Score).ThenByDescending(item => item.Notice.ClassificationDate)
                    : scored.OrderByDescending(item => item.Notice.ClassificationDate)
            };

            criteria.TotalCount = scored.Count;
            criteria.TotalPages = Math.Max(1, (int)Math.Ceiling(scored.Count / (double)PageSize));
            criteria.Page = Math.Clamp(criteria.Page, 1, criteria.TotalPages);
            criteria.Results = ordered
                .Skip((criteria.Page - 1) * PageSize)
                .Take(PageSize)
                .Select(item => item.Notice)
                .ToList();

            // Options for the filter drop-down lists
            criteria.Categories = await _context.Notices.Select(notice => notice.ProductCodeName)
                .Where(value => value != "").Distinct().OrderBy(value => value).ToListAsync();
            criteria.Firms = await _context.Notices.Select(notice => notice.FirmName)
                .Where(value => value != "").Distinct().OrderBy(value => value).ToListAsync();

            return criteria;
        }

        // Splits the search text into lower-case words, ignoring very short words
        public static List<string> SplitWords(string? text) =>
            (text ?? string.Empty)
                .ToLowerInvariant()
                .Split(new[] { ' ', ',', ';', '.', '/', '(', ')' }, StringSplitOptions.RemoveEmptyEntries)
                .Where(word => word.Length > 1)
                .Distinct()
                .ToList();

        // Returns 0 if any word is missing, otherwise a weighted relevance score
        public static int Score(Notice notice, List<string> words)
        {
            if (words.Count == 0)
            {
                return 0;
            }

            var score = 0;
            foreach (var word in words)
            {
                var wordScore = 0;
                if (Contains(notice.TradeName, word)) wordScore += 5;
                if (Contains(notice.ProductCodeName, word)) wordScore += 4;
                if (Contains(notice.FirmName, word)) wordScore += 3;
                if (Contains(notice.RecallNumber, word) || Contains(notice.ProductCode, word)) wordScore += 3;
                if (Contains(notice.RecallReason, word)) wordScore += 2;
                if (Contains(notice.ProductDescription, word)) wordScore += 1;

                if (wordScore == 0)
                {
                    return 0;
                }
                score += wordScore;
            }

            return score;
        }

        private static bool Contains(string field, string word) =>
            field.Contains(word, StringComparison.OrdinalIgnoreCase);
    }
}
