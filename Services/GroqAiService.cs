using System.Text;
using System.Text.Json;
using Api_TutorIdiomas.Models.DTOs;
using Api_TutorIdiomas.Settings;
using Microsoft.Extensions.Options;

namespace Api_TutorIdiomas.Services
{
    public class GroqAiService
    {
        private readonly HttpClient _httpClient;
        private readonly GroqSettings _groqSettings;

        public GroqAiService(HttpClient httpClient, IOptions<GroqSettings> groqSettings)
        {
            _httpClient = httpClient;
            _groqSettings = groqSettings.Value;
            _httpClient.DefaultRequestHeaders.Add("Authorization", $"Bearer {_groqSettings.ApiKey}");
        }

        // ✅ HACER PÚBLICO
        public async Task<string> QueryLlamaAsync(string prompt)
        {
            var requestBody = new
            {
                model = _groqSettings.LlamaModel,
                messages = new[] { new { role = "user", content = prompt } },
                temperature = 0.7,
                max_tokens = 500
            };

            var json = JsonSerializer.Serialize(requestBody);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            var response = await _httpClient.PostAsync($"{_groqSettings.ApiUrl}/chat/completions", content);
            response.EnsureSuccessStatusCode();

            var responseJson = await response.Content.ReadAsStringAsync();
            using var doc = JsonDocument.Parse(responseJson);
            return doc.RootElement.GetProperty("choices")[0].GetProperty("message").GetProperty("content").GetString() ?? "";
        }

        // Transcripción de audio con Whisper
        public async Task<string> TranscribeAudioAsync(byte[] audioData)
        {
            using var content = new MultipartFormDataContent();
            var fileContent = new ByteArrayContent(audioData);
            fileContent.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("audio/wav");
            content.Add(fileContent, "file", "audio.wav");
            content.Add(new StringContent(_groqSettings.WhisperModel), "model");

            var response = await _httpClient.PostAsync($"{_groqSettings.ApiUrl}/audio/transcriptions", content);
            response.EnsureSuccessStatusCode();

            var json = await response.Content.ReadAsStringAsync();
            using var doc = JsonDocument.Parse(json);
            return doc.RootElement.GetProperty("text").GetString() ?? "";
        }

        // Corrección gramatical con Llama
        public async Task<string> CorrectGrammarAsync(string originalText, string expectedText)
        {
            var prompt = $@"
Eres un tutor de idiomas. El usuario debía decir: '{expectedText}'.
Pero dijo: '{originalText}'.
Analiza la pronunciación y gramática. Da feedback amigable y sugerencias de mejora. Respuesta en español, máximo 150 palabras.";

            return await QueryLlamaAsync(prompt);
        }
    }
}