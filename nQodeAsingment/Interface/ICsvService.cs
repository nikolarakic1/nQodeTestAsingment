using nQodeAsingment.Models;

namespace nQodeAsingment.Interface
{
    public interface ICsvService
    {
        public Task<List<ExpenseClaim>> ReadClaimsAsync(CancellationToken cancellationToken = default);
        public Task WriteResultsAsync(IReadOnlyList<ExpenseResult> results, CancellationToken cancellationToken = default);
    }
}
