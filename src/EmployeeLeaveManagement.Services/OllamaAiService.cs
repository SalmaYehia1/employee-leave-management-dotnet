using System; // FIX: Required for 'new Uri()'
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace EmployeeLeaveManagement.Services
{
    public interface IOllamaAiService
    {
        Task<string> GenerateResponseAsync(string prompt);
        Task<float[]> GenerateEmbeddingAsync(string text);
    }

    public class OllamaAiService : IOllamaAiService
    {
        private readonly HttpClient _httpClient;

        public OllamaAiService(HttpClient httpClient)
        {
            _httpClient = httpClient;
            _httpClient.BaseAddress = new Uri("http://localhost:11434/");
        }

        public async Task<string> GenerateResponseAsync(string prompt)
        {
            // Placeholder for your text generation logic
            return "Response";
        }

        public async Task<float[]> GenerateEmbeddingAsync(string text)
        {
            var requestBody = new
            {
                model = "nomic-embed-text", 
                prompt = text
            };

            var content = new StringContent(JsonSerializer.Serialize(requestBody), Encoding.UTF8, "application/json");
            var response = await _httpClient.PostAsync("api/embeddings", content);
            
            if (!response.IsSuccessStatusCode) return Array.Empty<float>();

            var jsonResponse = await response.Content.ReadAsStringAsync();
            using var doc = JsonDocument.Parse(jsonResponse);
            
            var embeddingProp = doc.RootElement.GetProperty("embedding");
            var vector = new float[embeddingProp.GetArrayLength()];
            
            for (int i = 0; i < vector.Length; i++)
            {
                vector[i] = embeddingProp[i].GetSingle();
            }

            return vector;
        }
    }
}