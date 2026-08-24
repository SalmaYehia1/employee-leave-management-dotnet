using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.Caching.Memory;
using Qdrant.Client;
using Qdrant.Client.Grpc;
using static Qdrant.Client.Grpc.Conditions;

namespace EmployeeLeaveManagement.Services
{
    public interface ISemanticSearchService
    {
        Task<List<int>> SearchEmployeesAsync(string query, int companyId);
    }

    public class SemanticSearchService : ISemanticSearchService
    {
        private readonly QdrantClient _qdrantClient;
        private readonly IOllamaAiService _ollamaService;
        private readonly IMemoryCache _cache; // Added Memory Cache

        public SemanticSearchService(
            QdrantClient qdrantClient, 
            IOllamaAiService ollamaService,
            IMemoryCache cache)
        {
            _qdrantClient = qdrantClient;
            _ollamaService = ollamaService;
            _cache = cache;
        }

        public async Task<List<int>> SearchEmployeesAsync(string query, int companyId)
        {
            // Normalize the query so " Frontend " and "frontend" use the same cache
            var normalizedQuery = query.Trim().ToLowerInvariant();
            var cacheKey = $"semantic_search:{companyId}:{normalizedQuery}";

            // 1. Check if this exact search was already computed recently
            if (_cache.TryGetValue(cacheKey, out List<int>? cachedResults) && cachedResults != null)
            {
                // Return instantly! Zero hits to Ollama, Zero hits to Qdrant.
                return cachedResults; 
            }

            // 2. If not cached, turn the query into a vector using Ollama
            var queryVector = await _ollamaService.GenerateEmbeddingAsync(normalizedQuery);

            if (queryVector.Length == 0) return new List<int>();

            // 3. Ask Qdrant to find the closest matches securely
            var searchResults = await _qdrantClient.QueryAsync(
                collectionName: "employee_profiles",
                query: queryVector,
                filter: Match("company_id", companyId),
                limit: 5
            );

            // 4. Extract the IDs
            var employeeIds = searchResults
                .Select(result => (int)result.Payload["employee_id"].IntegerValue)
                .ToList();

            // 5. Save the result in the cache for 30 minutes
            _cache.Set(cacheKey, employeeIds, TimeSpan.FromMinutes(30));

            return employeeIds;
        }
    }
}
