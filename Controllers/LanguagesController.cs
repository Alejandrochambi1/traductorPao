using Api_TutorIdiomas.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Api_TutorIdiomas.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class LanguagesController : ControllerBase
    {
        private readonly ILanguageRepository _languageRepo;
        private readonly ILessonRepository _lessonRepo;

        public LanguagesController(ILanguageRepository languageRepo, ILessonRepository lessonRepo)
        {
            _languageRepo = languageRepo;
            _lessonRepo = lessonRepo;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var languages = await _languageRepo.GetAllAsync();
            return Ok(languages);
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var language = await _languageRepo.GetByIdAsync(id);
            if (language == null)
                return NotFound(new { error = "Idioma no encontrado" });
            return Ok(language);
        }

        [HttpGet("{id}/lessons")]
        public async Task<IActionResult> GetLessons(int id)
        {
            var lessons = await _lessonRepo.GetByLanguageAsync(id);
            if (!lessons.Any())
                return Ok(new { message = "No hay lecciones disponibles para este idioma", data = new List<object>() });
            return Ok(lessons);
        }
    }
}