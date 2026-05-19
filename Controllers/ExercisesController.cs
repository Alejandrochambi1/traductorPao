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
    public class ExercisesController : ControllerBase
    {
        private readonly IExerciseRepository _exerciseRepo;
        private readonly IProgressRepository _progressRepo;
        private readonly GroqAiService _groqService;

        public ExercisesController(
            IExerciseRepository exerciseRepo,
            IProgressRepository progressRepo,
            GroqAiService groqService)
        {
            _exerciseRepo = exerciseRepo;
            _progressRepo = progressRepo;
            _groqService = groqService;
        }

        [HttpGet("lesson/{lessonId}")]
        public async Task<IActionResult> GetByLesson(int lessonId)
        {
            var exercises = await _exerciseRepo.GetByLessonAsync(lessonId);
            if (!exercises.Any())
                return Ok(new { message = "No hay ejercicios para esta lección", data = new List<object>() });
            return Ok(exercises);
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var exercise = await _exerciseRepo.GetByIdAsync(id);
            if (exercise == null)
                return NotFound(new { error = "Ejercicio no encontrado" });
            return Ok(exercise);
        }

        [HttpPost("{id}/submit")]
        public async Task<IActionResult> SubmitAnswer(int id, [FromBody] ExerciseSubmitDto request)
        {
            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userId))
                return Unauthorized();

            var exercise = await _exerciseRepo.GetByIdAsync(id);
            if (exercise == null)
                return NotFound(new { error = "Ejercicio no encontrado" });

            int score = 0;
            string feedback = "";

            // Evaluar según tipo de ejercicio
            if (exercise.Type == "translation")
            {
                // Parsear contenido JSON
                var content = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, string>>(exercise.Content);
                var expectedAnswer = content?["answer"] ?? "";
                score = CalculateTranslationScore(request.UserAnswer, expectedAnswer);
                feedback = score >= 70 ? "¡Correcto! ✅" : "Respuesta incorrecta. Sigue practicando 📚";
            }
            else if (exercise.Type == "grammar")
            {
                var content = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, object>>(exercise.Content);
                var correctAnswer = content?["correct"]?.ToString() ?? "";
                score = request.UserAnswer?.ToLower() == correctAnswer.ToLower() ? 100 : 0;
                feedback = score == 100 ? "¡Excelente gramática! 🎉" : $"La respuesta correcta es: {correctAnswer}";
            }
            else if (exercise.Type == "pronunciation")
            {
                // Usar Groq para evaluar pronunciación
                var feedbackResp = await _groqService.CorrectGrammarAsync(request.UserAnswer, request.ExpectedPhrase ?? "");
                score = CalculateSimilarity(request.UserAnswer, request.ExpectedPhrase ?? "");
                feedback = feedbackResp;
            }

            // Guardar progreso
            await _progressRepo.UpdateExerciseScoreAsync(Guid.Parse(userId), id, score);

            return Ok(new
            {
                score,
                feedback,
                correct = score >= 70,
                message = score >= 70 ? "¡Bien hecho!" : "Sigue practicando"
            });
        }

        [HttpGet("{id}/hint")]
        public async Task<IActionResult> GetHint(int id)
        {
            var exercise = await _exerciseRepo.GetByIdAsync(id);
            if (exercise == null)
                return NotFound();

            string hint = "";
            if (exercise.Type == "translation")
            {
                var content = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, string>>(exercise.Content);
                hint = content?.ContainsKey("hint") == true ? content["hint"] : "Piensa en el contexto de la frase";
            }
            else if (exercise.Type == "pronunciation")
            {
                var content = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, string>>(exercise.Content);
                hint = content?.ContainsKey("hint") ?? false ? content["hint"] : "Escucha atentamente los sonidos vocálicos";
            }
            else
            {
                hint = "Revisa la conjugación del verbo";
            }

            return Ok(new { hint });
        }

        private int CalculateTranslationScore(string userAnswer, string expectedAnswer)
        {
            if (string.IsNullOrEmpty(userAnswer) || string.IsNullOrEmpty(expectedAnswer))
                return 0;

            userAnswer = userAnswer.ToLower().Trim();
            expectedAnswer = expectedAnswer.ToLower().Trim();

            if (userAnswer == expectedAnswer) return 100;

            // Coincidencia parcial
            var userWords = userAnswer.Split(' ');
            var expectedWords = expectedAnswer.Split(' ');
            var matches = userWords.Count(w => expectedWords.Contains(w));

            return matches * 100 / expectedWords.Length;
        }

        private int CalculateSimilarity(string input, string expected)
        {
            if (string.IsNullOrEmpty(input) || string.IsNullOrEmpty(expected))
                return 0;

            input = input.ToLower().Trim();
            expected = expected.ToLower().Trim();

            if (input == expected) return 100;

            // Algoritmo simple de coincidencia de caracteres
            int matches = 0;
            for (int i = 0; i < Math.Min(input.Length, expected.Length); i++)
            {
                if (input[i] == expected[i]) matches++;
            }

            return matches * 100 / Math.Max(input.Length, expected.Length);
        }
    }
}