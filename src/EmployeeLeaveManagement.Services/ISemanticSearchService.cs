using OpenAI.Embeddings;
using Microsoft.EntityFrameworkCore;
using EmployeeLeaveManagement.Repository;

namespace EmployeeLeaveManagement.Api.Services;

public interface ISemanticSearchService
{
    Task<List<int>> SearchEmployeesAsync(string naturalLanguageQuery, int companyId);
}

public class SemanticSearchService : ISemanticSearchService
{
    private readonly AppDbContext _context;
    private readonly string _openAiApiKey;

    public SemanticSearchService(AppDbContext context, IConfiguration configuration)
    {
        _context = context;
        _openAiApiKey = configuration["OpenAI:ApiKey"] ?? string.Empty;
    }

    public async Task<List<int>> SearchEmployeesAsync(string naturalLanguageQuery, int companyId)
    {
        var client = new EmbeddingClient("text-embedding-3-small", _openAiApiKey);

        // 1. Generate embedding for the natural language search query
        var queryEmbeddingResult = await client.GenerateEmbeddingAsync(naturalLanguageQuery);
        ReadOnlyMemory<float> queryVector = queryEmbeddingResult.Value.ToFloats();

        // 2. Fetch company employees who have a profile summary
        var employees = await _context.Employees
            .Where(e => e.CompanyId == companyId && e.ProfileSummary != null)
            .ToListAsync();

        var scoredEmployees = new List<(int EmployeeId, float Score)>();

        foreach (var emp in employees)
        {
            var empEmbeddingResult = await client.GenerateEmbeddingAsync(emp.ProfileSummary ?? string.Empty);
            ReadOnlyMemory<float> empVector = empEmbeddingResult.Value.ToFloats();

            float similarity = CosineSimilarity(queryVector.Span, empVector.Span);
            scoredEmployees.Add((emp.Id, similarity));
        }

        // Return top matches sorted by highest similarity score
        return scoredEmployees
            .OrderByDescending(x => x.Score)
            .Where(x => x.Score > 0.25f) // Similarity threshold
            .Select(x => x.EmployeeId)
            .ToList();
    }

    private static float CosineSimilarity(ReadOnlySpan<float> v1, ReadOnlySpan<float> v2)
    {
        float dotProduct = 0, normA = 0, normB = 0;
        for (int i = 0; i < v1.Length; i++)
        {
            dotProduct += v1[i] * v2[i];
            normA += v1[i] * v1[i];
            normB += v2[i] * v2[i];
        }
        return dotProduct / (MathF.Sqrt(normA) * MathF.Sqrt(normB));
    }
}