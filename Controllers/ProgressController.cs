using Api_TutorIdiomas.Data;
using Api_TutorIdiomas.Repositories;
using Api_TutorIdiomas.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace Api_TutorIdiomas.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class ProgressController : ControllerBase
    {
        private readonly IProgressRepository _progressRepo;
        private readonly IUserRepository _userRepo;
        private readonly BdContext _context;

        public ProgressController(
            IProgressRepository progressRepo,
            IUserRepository userRepo,
            BdContext context)
        {
            _progressRepo = progressRepo;
            _userRepo = userRepo;
            _context = context;
        }

        [HttpGet("me")]
        public async Task<IActionResult> GetMyProgress()
        {
            var userId = GetUserId();
            if (userId == null) return Unauthorized();

            var progress = await _progressRepo.GetByUserAsync(userId.Value);

            var totalLessons = progress.Count;
            var completedLessons = progress.Count(p => p.Completed);
            var totalScore = progress.Sum(p => p.Score);
            var totalXp = await _progressRepo.GetTotalXpByUserAsync(userId.Value);

            var streak = await CalculateStreak(userId.Value);
            var level = (totalXp / 500) + 1;
            var xpToNextLevel = 500 - (totalXp % 500);

            return Ok(new
            {
                level,
                totalXp,
                xpToNextLevel,
                streak,
                totalLessons,
                completedLessons,
                completionPercentage = totalLessons > 0 ? (completedLessons * 100 / totalLessons) : 0,
                averageScore = totalLessons > 0 ? totalScore / totalLessons : 0
            });
        }

        [HttpGet("me/language/{languageId}")]
        public async Task<IActionResult> GetProgressByLanguage(int languageId)
        {
            var userId = GetUserId();
            if (userId == null) return Unauthorized();

            var progress = await _progressRepo.GetByUserAndLanguageAsync(userId.Value, languageId);
            var currentLevel = await GetUserLevel(userId.Value, languageId);

            return Ok(new
            {
                languageId,
                totalLessons = progress.Count,
                completedLessons = progress.Count(p => p.Completed),
                currentLevel,
                progress = progress.Select(p => new
                {
                    p.LessonId,
                    p.Lesson?.Title,
                    p.Score,
                    p.Completed,
                    p.CompletedAt
                })
            });
        }

        [HttpPost("lesson/{lessonId}/complete")]
        public async Task<IActionResult> CompleteLesson(int lessonId, [FromBody] CompleteLessonRequest request)
        {
            var userId = GetUserId();
            if (userId == null) return Unauthorized();

            var lesson = await _context.Lessons.FindAsync(lessonId);
            if (lesson == null)
                return NotFound(new { error = "Lección no encontrada" });

            var result = await _progressRepo.UpdateLessonProgressAsync(userId.Value, lessonId, request.Score, request.Completed);

            int xpEarned = 0;
            if (request.Completed && result.Completed && result.CompletedAt?.Date == DateTime.UtcNow.Date)
            {
                xpEarned = lesson.XpReward;
            }

            var nextLesson = await _progressRepo.GetNextLessonAsync(userId.Value, lessonId);

            return Ok(new
            {
                completed = result.Completed,
                score = result.Score,
                xpEarned = xpEarned,
                nextLessonUnlocked = nextLesson != null,
                nextLessonId = nextLesson?.Id,
                nextLessonTitle = nextLesson?.Title,
                message = result.Completed ? $"¡Lección completada! +{xpEarned} XP 🎉" : "Sigue practicando 💪"
            });
        }

        [HttpGet("streak")]
        public async Task<IActionResult> GetStreak()
        {
            var userId = GetUserId();
            if (userId == null) return Unauthorized();

            var streak = await CalculateStreak(userId.Value);

            return Ok(new
            {
                currentStreak = streak,
                message = streak >= 7 ? "¡🔥 Racha increíble! Sigue así" :
                         streak >= 3 ? "¡Bien! Mantén tu racha" : "Practica cada día para aumentar tu racha"
            });
        }

        [HttpGet("leaderboard")]
        public async Task<IActionResult> GetLeaderboard([FromQuery] int limit = 10)
        {
            var leaderboard = await _progressRepo.GetLeaderboardAsync(limit);
            return Ok(leaderboard);
        }

        // ==================== MÉTODOS PRIVADOS ====================

        private Guid? GetUserId()
        {
            var userIdStr = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdStr)) return null;
            return Guid.Parse(userIdStr);
        }

        private async Task<int> CalculateStreak(Guid userId)
        {
            var progress = await _progressRepo.GetByUserAsync(userId);
            var completedDates = progress
                .Where(p => p.Completed && p.CompletedAt.HasValue)
                .Select(p => p.CompletedAt!.Value.Date)
                .Distinct()
                .OrderByDescending(d => d)
                .ToList();

            if (!completedDates.Any()) return 0;

            var streak = 1;
            var currentDate = completedDates.First();

            for (int i = 1; i < completedDates.Count; i++)
            {
                var expectedDate = currentDate.AddDays(-1);
                if (completedDates[i] == expectedDate)
                {
                    streak++;
                    currentDate = expectedDate;
                }
                else
                {
                    break;
                }
            }

            return streak;
        }

        private async Task<int> GetUserLevel(Guid userId, int languageId)
        {
            var progress = await _progressRepo.GetByUserAndLanguageAsync(userId, languageId);
            var completedCount = progress.Count(p => p.Completed);

            if (completedCount >= 20) return 3;
            if (completedCount >= 10) return 2;
            return 1;
        }
    }

    public class CompleteLessonRequest
    {
        public int Score { get; set; }
        public bool Completed { get; set; }
        public int TimeSpentSeconds { get; set; }
    }
}