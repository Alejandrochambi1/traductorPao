using Api_TutorIdiomas.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace Api_TutorIdiomas.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class GrammarController : ControllerBase
    {
        private readonly GroqAiService _groqService;

        public GrammarController(GroqAiService groqService)
        {
            _groqService = groqService;
        }

        [HttpPost("correct")]
        public async Task<IActionResult> CorrectText([FromBody] GrammarCorrectionRequest request)
        {
            if (string.IsNullOrEmpty(request.Text))
                return BadRequest(new { error = "El texto es requerido" });

            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            var correction = await _groqService.CorrectGrammarAsync(request.Text, request.ExpectedText ?? "");

            return Ok(new
            {
                originalText = request.Text,
                correction,
                suggestions = ExtractSuggestions(correction)
            });
        }

        [HttpPost("exercise/complete")]
        public async Task<IActionResult> CompleteExercise([FromBody] FillBlankRequest request)
        {
            var prompt = $@"
Evalúa la siguiente respuesta para un ejercicio de completar en inglés:
Frase: '{request.Sentence}'
Respuesta del usuario: '{request.UserAnswer}'
Respuesta correcta: '{request.CorrectAnswer}'

Da feedback breve (máximo 50 palabras) y una puntuación del 0 al 100.";

            var feedback = await _groqService.QueryLlamaAsync(prompt);

            return Ok(new
            {
                correct = request.UserAnswer?.ToLower() == request.CorrectAnswer?.ToLower(),
                feedback,
                score = request.UserAnswer?.ToLower() == request.CorrectAnswer?.ToLower() ? 100 : 0
            });
        }

        [HttpPost("exercise/translate")]
        public async Task<IActionResult> TranslateExercise([FromBody] TranslationRequest request)
        {
            var prompt = $@"
                Evalúa la siguiente traducción:
                Texto original: '{request.OriginalText}'
                Traducción del usuario: '{request.UserTranslation}'
                Traducción correcta: '{request.CorrectTranslation}'

                Evalúa precisión (0-100) y da sugerencias de mejora.";

            var feedback = await _groqService.QueryLlamaAsync(prompt);

            return Ok(new
            {
                score = CalculateTranslationScore(request.UserTranslation, request.CorrectTranslation),
                feedback
            });
        }

        private int CalculateTranslationScore(string userTranslation, string correctTranslation)
        {
            if (string.IsNullOrEmpty(userTranslation) || string.IsNullOrEmpty(correctTranslation))
                return 0;

            userTranslation = userTranslation.ToLower().Trim();
            correctTranslation = correctTranslation.ToLower().Trim();

            if (userTranslation == correctTranslation) return 100;

            var userWords = userTranslation.Split(' ');
            var correctWords = correctTranslation.Split(' ');
            var matches = userWords.Count(w => correctWords.Contains(w));

            return matches * 100 / correctWords.Length;
        }

        private string ExtractSuggestions(string feedback)
        {
            // Extraer partes relevantes del feedback
            if (feedback.Length > 200)
                return feedback.Substring(0, 200) + "...";
            return feedback;
        }
    }

    // DTOs
    public class GrammarCorrectionRequest
    {
        public string Text { get; set; } = string.Empty;
        public string? ExpectedText { get; set; }
    }

    public class FillBlankRequest
    {
        public string Sentence { get; set; } = string.Empty;
        public string UserAnswer { get; set; } = string.Empty;
        public string CorrectAnswer { get; set; } = string.Empty;
    }

    public class TranslationRequest
    {
        public string OriginalText { get; set; } = string.Empty;
        public string UserTranslation { get; set; } = string.Empty;
        public string CorrectTranslation { get; set; } = string.Empty;
    }
}