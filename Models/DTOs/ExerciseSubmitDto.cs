namespace Api_TutorIdiomas.Models.DTOs
{
    public class ExerciseSubmitDto
    {
        public string UserAnswer { get; set; } = string.Empty;
        public string? ExpectedPhrase { get; set; }
        public int TimeSpentSeconds { get; set; }
    }
}