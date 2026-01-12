using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace BookZone.Services
{
    // Rezultatul AI 
    public class AIResult
    {
        public string Answer { get; set; } = string.Empty;
        public bool Success { get; set; } = false;
        public string? ErrorMessage { get; set; }
    }

    // Interfata serviciului (pentru DI)
    public interface IAIService
    {
        Task<AIResult> AskAsync(string bookContext, string question);
    }

    public class GoogleBookAIService : IAIService
    {
        private readonly HttpClient _httpClient;
        private readonly string _apiKey;
        private readonly ILogger<GoogleBookAIService> _logger;

        // URL-ul de baza pentru Google Generative AI
        private const string BaseUrl =
            "https://generativelanguage.googleapis.com/v1beta/models/";

        // Model Gemini Flash
        private const string ModelName = "gemini-2.5-flash-lite";

        public GoogleBookAIService(
            IConfiguration configuration,
            ILogger<GoogleBookAIService> logger)
        {
            _httpClient = new HttpClient();

            _apiKey = configuration["GoogleAI:ApiKey"]
                ?? throw new ArgumentNullException(
                    "GoogleAI:ApiKey nu este configurat in appsettings.json");

            _logger = logger;

            _httpClient.DefaultRequestHeaders.Accept.Add(
                new System.Net.Http.Headers.MediaTypeWithQualityHeaderValue(
                    "application/json"));
        }

        public async Task<AIResult> AskAsync(string bookContext, string question)
        {
            try
            {
                // Prompt 
                var prompt = $@"
You are a book assistant.
Answer the question ONLY using the provided book information.
If the information does not exist, respond EXACTLY with:
""Momentan nu avem detalii despre acest aspect.""

BOOK INFORMATION:
{bookContext}

USER QUESTION:
""{question}""
";

                // Request Google AI
                var requestBody = new GoogleAiRequest
                {
                    Contents = new List<GoogleAiContent>
                    {
                        new GoogleAiContent
                        {
                            Parts = new List<GoogleAiPart>
                            {
                                new GoogleAiPart { Text = prompt }
                            }
                        }
                    },
                    GenerationConfig = new GoogleAiGenerationConfig
                    {
                        Temperature = 0.2,
                        MaxOutputTokens = 200
                    }
                };

                var jsonContent = JsonSerializer.Serialize(
                    requestBody,
                    new JsonSerializerOptions
                    {
                        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
                    });

                var content = new StringContent(
                    jsonContent, Encoding.UTF8, "application/json");

                var requestUrl =
                    $"{BaseUrl}{ModelName}:generateContent?key={_apiKey}";

                _logger.LogInformation(
                    "Trimitem cererea AI catre Google Gemini");

                var response = await _httpClient.PostAsync(
                    requestUrl, content);

                var responseContent =
                    await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogError(
                        "Eroare Google AI API: {StatusCode} - {Content}",
                        response.StatusCode, responseContent);

                    return new AIResult
                    {
                        Success = false,
                        ErrorMessage = response.StatusCode.ToString()
                    };
                }

                var googleResponse =
                    JsonSerializer.Deserialize<GoogleAiResponse>(
                        responseContent,
                        new JsonSerializerOptions
                        {
                            PropertyNameCaseInsensitive = true
                        });
                var answer =
                    googleResponse?.Candidates?
                        .FirstOrDefault()?
                        .Content?
                        .Parts?
                        .FirstOrDefault()?
                        .Text;

                if (string.IsNullOrWhiteSpace(answer))
                {
                    return new AIResult
                    {
                        Success = false,
                        ErrorMessage = "Raspuns gol de la Google AI"
                    };
                }

                return new AIResult
                {
                    Answer = CleanResponse(answer),
                    Success = true
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Eroare la comunicarea cu Google AI");

                return new AIResult
                {
                    Success = false,
                    ErrorMessage = ex.Message
                };
            }
        }

        private string CleanResponse(string response)
        {
            var cleaned = response.Trim();

            if (cleaned.StartsWith("```"))
            {
                cleaned = cleaned.Trim('`');
            }

            return cleaned.Trim();
        }
    }

    public class GoogleAiRequest
    {
        [JsonPropertyName("contents")]
        public List<GoogleAiContent> Contents { get; set; } = new();

        [JsonPropertyName("generationConfig")]
        public GoogleAiGenerationConfig? GenerationConfig { get; set; }
    }

    public class GoogleAiContent
    {
        [JsonPropertyName("parts")]
        public List<GoogleAiPart> Parts { get; set; } = new();
    }

    public class GoogleAiPart
    {
        [JsonPropertyName("text")]
        public string Text { get; set; } = string.Empty;
    }

    public class GoogleAiGenerationConfig
    {
        [JsonPropertyName("temperature")]
        public double Temperature { get; set; } = 0.7;

        [JsonPropertyName("maxOutputTokens")]
        public int MaxOutputTokens { get; set; } = 1024;
    }

    public class GoogleAiResponse
    {
        [JsonPropertyName("candidates")]
        public List<GoogleAiCandidate>? Candidates { get; set; }
    }

    public class GoogleAiCandidate
    {
        [JsonPropertyName("content")]
        public GoogleAiContent? Content { get; set; }
    }
}
