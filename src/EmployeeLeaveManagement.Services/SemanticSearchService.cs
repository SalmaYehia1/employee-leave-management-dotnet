using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Qdrant.Client;
using Qdrant.Client.Grpc;
using static Qdrant.Client.Grpc.Conditions;
using EmployeeLeaveManagement.Repository;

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
        private readonly AppDbContext _context;
        private readonly IMemoryCache _cache;

        public SemanticSearchService(
            QdrantClient qdrantClient, 
            IOllamaAiService ollamaService,
            AppDbContext context,
            MemoryCacheEntryOptions cacheOptions,
            IMemoryCache cache)
        {
            _qdrantClient = qdrantClient;
            _ollamaService = ollamaService;
            _context = context;
            _cache = cache;
        }

        public SemanticSearchService(
            QdrantClient qdrantClient, 
            IOllamaAiService ollamaService,
            AppDbContext context,
            IMemoryCache cache)
        {
            _qdrantClient = qdrantClient;
            _ollamaService = ollamaService;
            _context = context;
            _cache = cache;
        }

        public async Task<List<int>> SearchEmployeesAsync(string query, int companyId)
        {
            var normalizedQuery = query.Trim().ToLowerInvariant();
            var cacheKey = $"semantic_search:{companyId}:{normalizedQuery}";

            if (_cache.TryGetValue(cacheKey, out List<int>? cachedResults) && cachedResults != null)
            {
                return cachedResults;
            }

            // 1. Exact/Literal Keyword Matching from Database (Boosts exact keyword matches)
            var matchingEmployeeIds = await _context.Employees
                .Where(e => e.CompanyId == companyId && 
                            (e.ProfileSummary.ToLower().Contains(normalizedQuery) || 
                             e.FirstName.ToLower().Contains(normalizedQuery) || 
                             e.LastName.ToLower().Contains(normalizedQuery)))
                .Select(e => e.Id)
                .ToListAsync();

            // 2. Vector Semantic Search via Qdrant & Ollama
            var queryVector = await _ollamaService.GenerateEmbeddingAsync(normalizedQuery);
            if (queryVector.Length > 0)
            {
                var searchResults = await _qdrantClient.QueryAsync(
                    collectionName: "employee_profiles",
                    query: queryVector,
                    filter: Match("company_id", companyId),
                    limit: 5
                );

                var vectorEmployeeIds = searchResults
                    .Select(result => (int)result.Payload["employee_id"].IntegerValue)
                    .ToList();

                // 3. Combine both: Exact matches first, followed by semantic vector results (removing duplicates)
                matchingEmployeeIds = matchingEmployeeIds
                    .Union(vectorEmployeeIds)
                    .Take(5)
                    .ToList();
            }

            // 4. Cache results for 30 minutes
            _cache.Set(cacheKey, matchingEmployeeIds, TimeSpan.FromMinutes(30));

            return matchingEmployeeIds;
        }
    }
}