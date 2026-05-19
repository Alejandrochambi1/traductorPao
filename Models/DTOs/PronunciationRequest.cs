namespace Api_TutorIdiomas.Models.DTOs
{
    public class PronunciationRequest
    {
        public string AudioBase64 { get; set; } = string.Empty;
        public string ExpectedPhrase { get; set; } = string.Empty;
        public int ExerciseId { get; set; }
    }
}