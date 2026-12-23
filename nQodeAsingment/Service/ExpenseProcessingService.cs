using nQodeAsingment.Enums;
using nQodeAsingment.Interface;
using nQodeAsingment.Models;
using System.Security.Cryptography;

namespace nQodeAsingment.Service
{
    public class ExpenseProcessingService : IExpenseProcessingService
    {
        private readonly ICsvService _csvService;
        private readonly IAiService _aiService;
        private readonly IExpenseDecisionService _decisionService;
        private readonly ILogger<ExpenseProcessingService> _logger;
        private readonly string _documentsPath;

        public ExpenseProcessingService(
            ICsvService csvService,
            IAiService aiService,
            IExpenseDecisionService decisionService,
            ILogger<ExpenseProcessingService> logger,
            IWebHostEnvironment environment)
        {
            _csvService = csvService;
            _aiService = aiService;
            _decisionService = decisionService;
            _logger = logger;

            _documentsPath = Path.Combine(
                environment.ContentRootPath,
                "Data",
                "documents");
        }

        public async Task<IReadOnlyList<ExpenseResult>> ProcessExpensesAsync(
            CancellationToken cancellationToken = default)
        {
            var claims = await _csvService.ReadClaimsAsync(
                cancellationToken);

            var results = new List<ExpenseResult>();

            _logger.LogInformation(
                "Starting processing of {Count} expense claims.",
                claims.Count);

            var duplicateIds = await FindDuplicateClaimsAsync(
                claims,
                cancellationToken);

            _logger.LogInformation(
                "Found {Count} claims with duplicate documents.",
                duplicateIds.Count);

            foreach (var claim in claims)
            {
                cancellationToken.ThrowIfCancellationRequested();

                _logger.LogInformation(
                    "Processing claim {ClaimId} ({Current}/{Total}).",
                    claim.Id,
                    results.Count + 1,
                    claims.Count);

                var isDuplicate = duplicateIds.Contains(claim.Id);

                AIAnalysis? analysis = null;

                try
                {
                    analysis = await _aiService.AnalyzeExpenseAsync(
                        claim,
                        cancellationToken);

                    var result = _decisionService.MakeDecision(
                        claim,
                        analysis,
                        isDuplicate);

                    results.Add(result);

                    _logger.LogInformation(
                        "Claim {ClaimId}: {Category}, {Amount} EUR, {Decision}.",
                        result.Id,
                        result.Category,
                        result.AmountEur,
                        result.Decision);
                }
                catch (OperationCanceledException)
                    when (cancellationToken.IsCancellationRequested)
                {
                    throw;
                }
                catch (Exception ex)
                {
                    _logger.LogError(
                        ex,
                        "Failed to process claim {ClaimId}.",
                        claim.Id);

                    results.Add(new ExpenseResult
                    {
                        Id = claim.Id,

                        Category = analysis?.Category
                            ?? ExpenseCategory.Other,

                        AmountEur = analysis?.DocumentAmountEur
                            ?? claim.AmountEur,

                        Decision = ExpenseDecision.MANUAL_REVIEW,

                        Reasoning = "Processing failed. Verify the original document and claimed amount manually."
                    });
                }
            }

            await _csvService.WriteResultsAsync(
                results,
                cancellationToken);

            _logger.LogInformation(
                "Successfully processed {Count} expense claims.",
                results.Count);

            return results;
        }

        private async Task<HashSet<int>> FindDuplicateClaimsAsync(
            List<ExpenseClaim> claims,
            CancellationToken cancellationToken)
        {
            var documentHashes = new Dictionary<string, List<int>>();

            foreach (var claim in claims)
            {
                cancellationToken.ThrowIfCancellationRequested();

                var filePath = Path.Combine(
                    _documentsPath,
                    claim.Document);

                if (!File.Exists(filePath))
                {
                    _logger.LogWarning(
                        "Missing document for claim {ClaimId}.",
                        claim.Id);

                    continue;
                }

                try
                {
                    await using var stream = File.OpenRead(filePath);

                    var hashBytes = await SHA256.HashDataAsync(
                        stream,
                        cancellationToken);

                    var hash = Convert.ToHexString(hashBytes);

                    if (!documentHashes.TryGetValue(hash, out var ids))
                    {
                        ids = new List<int>();
                        documentHashes[hash] = ids;
                    }

                    ids.Add(claim.Id);
                }
                catch (Exception ex)
                    when (ex is IOException or UnauthorizedAccessException)
                {
                    _logger.LogError(
                        ex,
                        "Unable to read document for claim {ClaimId}.",
                        claim.Id);
                }
            }

            return documentHashes.Values
                .Where(ids => ids.Count > 1)
                .SelectMany(ids => ids)
                .ToHashSet();
        }
    }
}
