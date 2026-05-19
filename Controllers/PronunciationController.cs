using Api_TutorIdiomas.Models.DTOs;
using Api_TutorIdiomas.Repositories;
using Api_TutorIdiomas.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace Api_TutorIdiomas.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class PronunciationController : ControllerBase
    {
        private readonly PronunciationService _pronunciationService;
        private readonly IPronunciationRepository _pronunciationRepo;

        public PronunciationController(PronunciationService pronunciationService, IPronunciationRepository pronunciationRepo)
        {
            _pronunciationService = pronunciationService;
            _pronunciationRepo = pronunciationRepo;
        }

        [HttpPost("evaluate")]
        public async Task<IActionResult> Evaluate([FromBody] PronunciationRequest request)
        {
            var userId = GetUserId();
            if (userId == null) return Unauthorized();

            if (string.IsNullOrEmpty(request.AudioBase64))
                return BadRequest(new { error = "El audio es requerido" });

            if (string.IsNullOrEmpty(request.ExpectedPhrase))
                return BadRequest(new { error = "La frase esperada es requerida" });

            try
            {
                var result = await _pronunciationService.EvaluatePronunciationAsync(request, userId.Value);
                return Ok(result);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = $"Error al procesar: {ex.Message}" });
            }
        }

        [HttpPost("practice-word")]
        public async Task<IActionResult> PracticeWord([FromBody] PracticeWordRequest request)
        {
            var userId = GetUserId();
            if (userId == null) return Unauthorized();

            if (string.IsNullOrEmpty(request.Word))
                return BadRequest(new { error = "La palabra es requerida" });

            // Crear prompt específico para palabra
            var prompt = $@"
Eres un tutor de pronunciación. La palabra a practicar es: '{request.Word}'.
El usuario debe pronunciar correctamente esta palabra. 
Proporciona:
1. Desglose fonético simplificado
2. Consejos de pronunciación
3. Ejemplo en una frase";

            var feedback = await _pronunciationService.GetWordPracticeAsync(request.Word);

            return Ok(new
            {
                word = request.Word,
                phoneticHint = GetPhoneticHint(request.Word),
                tips = GetPronunciationTips(request.Word),
                example = GetExampleSentence(request.Word),
                feedback
            });
        }

        [HttpGet("history")]
        public async Task<IActionResult> GetHistory([FromQuery] int limit = 20)
        {
            var userId = GetUserId();
            if (userId == null) return Unauthorized();

            var history = await _pronunciationRepo.GetByUserAsync(userId.Value);
            var recent = history.OrderByDescending(h => h.CreatedAt).Take(limit);

            return Ok(recent.Select(h => new
            {
                h.Id,
                h.RecognizedText,
                h.ExpectedText,
                h.Score,
                h.CreatedAt,
                h.ExerciseId
            }));
        }

        [HttpGet("history/{exerciseId}")]
        public async Task<IActionResult> GetHistoryByExercise(int exerciseId)
        {
            var userId = GetUserId();
            if (userId == null) return Unauthorized();

            var history = await _pronunciationRepo.GetByExerciseAsync(exerciseId);
            var userHistory = history.Where(h => h.UserId == userId.Value);

            return Ok(userHistory.Select(h => new
            {
                h.Id,
                h.RecognizedText,
                h.ExpectedText,
                h.Score,
                h.CreatedAt
            }));
        }

        [HttpGet("stats")]
        public async Task<IActionResult> GetStats()
        {
            var userId = GetUserId();
            if (userId == null) return Unauthorized();

            var attempts = await _pronunciationRepo.GetByUserAsync(userId.Value);
            var averageScore = attempts.Any() ? attempts.Average(a => a.Score) : 0;
            var totalAttempts = attempts.Count;
            var bestScore = attempts.Any() ? attempts.Max(a => a.Score) : 0;

            // Palabras más difíciles (con menor puntaje)
            var difficultWords = attempts
                .Where(a => a.Score < 60)
                .Select(a => a.ExpectedText)
                .Distinct()
                .Take(5)
                .ToList();

            return Ok(new
            {
                averageScore = Math.Round(averageScore, 1),
                totalAttempts,
                bestScore,
                difficultWords,
                message = averageScore >= 80 ? "¡Excelente pronunciación! 🌟" :
                         averageScore >= 60 ? "Buen trabajo, sigue practicando 👍" :
                         "Practica más los sonidos difíciles 📚"
            });
        }

        [HttpGet("difficult-words")]
        public async Task<IActionResult> GetDifficultWords()
        {
            var userId = GetUserId();
            if (userId == null) return Unauthorized();

            var attempts = await _pronunciationRepo.GetByUserAsync(userId.Value);

            var difficultWords = attempts
                .Where(a => a.Score < 60)
                .GroupBy(a => a.ExpectedText)
                .Select(g => new
                {
                    Word = g.Key,
                    AverageScore = Math.Round(g.Average(a => a.Score), 1),
                    Attempts = g.Count()
                })
                .OrderBy(w => w.AverageScore)
                .Take(10)
                .ToList();

            return Ok(difficultWords);
        }

        // ==================== MÉTODOS PRIVADOS ====================

        private Guid? GetUserId()
        {
            var userIdStr = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdStr)) return null;
            return Guid.Parse(userIdStr);
        }

        private string GetPhoneticHint(string word)
        {
            // Diccionario simplificado de fonética
            var phonetics = new Dictionary<string, string>
            {
                { "hello", "/həˈləʊ/" },
                { "world", "/wɜːld/" },
                { "pronunciation", "/prəˌnʌnsiˈeɪʃən/" },
                { "language", "/ˈlæŋɡwɪdʒ/" }
            };

            return phonetics.ContainsKey(word.ToLower()) ? phonetics[word.ToLower()] : "/" + word.ToLower() + "/";
        }

        private string GetPronunciationTips(string word)
        {
            if (word.Length > 5)
                return $"Divide '{word}' en sílabas para practicar";
            return $"Repite '{word}' lentamente, luego más rápido";
        }

        private string GetExampleSentence(string word)
        {
            return $"Practica diciendo: 'The word {word} is important to learn'";
        }
    }

    public class PracticeWordRequest
    {
        public string Word { get; set; } = string.Empty;
    }
}