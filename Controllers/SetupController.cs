using Api_TutorIdiomas.Data;
using Api_TutorIdiomas.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Api_TutorIdiomas.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class SetupController : ControllerBase
    {
        private readonly BdContext _context;
        public SetupController(BdContext context) => _context = context;

        [HttpPost("inicializar-sistema")]
        public async Task<IActionResult> Initialize()
        {
            var resultados = new List<string>();

            // 1. Crear idiomas si no existen
            if (!await _context.Languages.AnyAsync())
            {
                var languages = new[]
                {
                    new Language { Id = 1, Name = "Inglés", Code = "en", FlagIcon = "🇺🇸" },
                    new Language { Id = 2, Name = "Español", Code = "es", FlagIcon = "🇪🇸" },
                    new Language { Id = 3, Name = "Francés", Code = "fr", FlagIcon = "🇫🇷" },
                    new Language { Id = 4, Name = "Alemán", Code = "de", FlagIcon = "🇩🇪" },
                    new Language { Id = 5, Name = "Italiano", Code = "it", FlagIcon = "🇮🇹" }
                };
                _context.Languages.AddRange(languages);
                resultados.Add("Idiomas creados (Inglés, Español, Francés, Alemán, Italiano)");
            }

            // 2. Crear lecciones base
            if (!await _context.Lessons.AnyAsync())
            {
                var lessons = new[]
                {
                    new Lesson { Id = 1, LanguageId = 1, Title = "Saludos y Presentaciones", Level = 1, XpReward = 50 },
                    new Lesson { Id = 2, LanguageId = 1, Title = "Números y Contar", Level = 1, XpReward = 50 },
                    new Lesson { Id = 3, LanguageId = 1, Title = "Familia y Amigos", Level = 1, XpReward = 60 },
                    new Lesson { Id = 4, LanguageId = 2, Title = "Saludos en Español", Level = 1, XpReward = 50 },
                    new Lesson { Id = 5, LanguageId = 3, Title = "Bonjour! Saludos", Level = 1, XpReward = 50 }
                };
                _context.Lessons.AddRange(lessons);
                resultados.Add("Lecciones base creadas");
            }

            // 3. Crear ejercicios de ejemplo
            if (!await _context.Exercises.AnyAsync())
            {
                var exercises = new[]
                {
                    new Exercise { Id = 1, LessonId = 1, Type = "pronunciation", Content = @"{""phrase"":""Hello, how are you?"",""hint"":""Di: Jelo, jau ar iu?""}" },
                    new Exercise { Id = 2, LessonId = 1, Type = "translation", Content = @"{""question"":""¿Cómo se dice 'Buenos días'?"",""answer"":""Good morning""}" },
                    new Exercise { Id = 3, LessonId = 2, Type = "pronunciation", Content = @"{""phrase"":""One, two, three"",""hint"":""Di: Uan, tu, zri""}" }
                };
                _context.Exercises.AddRange(exercises);
                resultados.Add("Ejercicios de ejemplo creados");
            }

            // 4. Crear usuario ADMIN si no existe
            if (!await _context.Users.AnyAsync(u => u.Email == "admin@tutor.com"))
            {
                var adminId = Guid.NewGuid();
                var admin = new User
                {
                    Id = adminId,
                    Email = "admin@tutor.com",
                    PasswordHash = BCrypt.Net.BCrypt.HashPassword("Admin123"),
                    Role = "Admin",
                    CreatedAt = DateTime.UtcNow
                };
                _context.Users.Add(admin);
                resultados.Add("Usuario ADMIN creado (email: admin@tutor.com, contraseña: Admin123)");
            }

            // 5. Crear usuario de prueba
            if (!await _context.Users.AnyAsync(u => u.Email == "test@test.com"))
            {
                var testId = Guid.NewGuid();
                var testUser = new User
                {
                    Id = testId,
                    Email = "test@test.com",
                    PasswordHash = BCrypt.Net.BCrypt.HashPassword("123456"),
                    Role = "User",
                    CreatedAt = DateTime.UtcNow
                };
                _context.Users.Add(testUser);
                resultados.Add("Usuario TEST creado (email: test@test.com, contraseña: 123456)");
            }

            await _context.SaveChangesAsync();

            return Ok(new
            {
                message = "Sistema de Tutor de Idiomas inicializado correctamente",
                detalles = resultados
            });
        }

        [HttpGet("verificar-estado")]
        public async Task<IActionResult> VerificarEstado()
        {
            var estado = new
            {
                Idiomas = await _context.Languages.CountAsync(),
                Lecciones = await _context.Lessons.CountAsync(),
                Ejercicios = await _context.Exercises.CountAsync(),
                Usuarios = await _context.Users.CountAsync(),
                Progresos = await _context.UserProgress.CountAsync()
            };

            return Ok(estado);
        }
    }
}