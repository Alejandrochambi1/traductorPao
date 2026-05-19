using Api_TutorIdiomas.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace Api_TutorIdiomas.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class LessonsController : ControllerBase
    {
        private readonly ILessonRepository _lessonRepo;
        private readonly IProgressRepository _progressRepo;

        public LessonsController(ILessonRepository lessonRepo, IProgressRepository progressRepo)
        {
            _lessonRepo = lessonRepo;
            _progressRepo = progressRepo;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var lessons = await _lessonRepo.GetAllAsync();
            return Ok(lessons);
        }

        [HttpGet("language/{languageId}")]
        public async Task<IActionResult> GetByLanguage(int languageId)
        {
            var lessons = await _lessonRepo.GetByLanguageAsync(languageId);

            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (userId != null)
            {
                var progress = await _progressRepo.GetByUserAsync(Guid.Parse(userId));
                var result = lessons.Select(l => new {
                    l.Id,
                    l.Title,
                    l.Level,
                    l.XpReward,
                    Completed = progress.Any(p => p.LessonId == l.Id && p.Completed),
                    Score = progress.FirstOrDefault(p => p.LessonId == l.Id)?.Score ?? 0
                });
                return Ok(result);
            }

            return Ok(lessons);
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var lesson = await _lessonRepo.GetByIdAsync(id);
            if (lesson == null)
                return NotFound(new { error = "Lección no encontrada" });
            return Ok(lesson);
        }
    }
}