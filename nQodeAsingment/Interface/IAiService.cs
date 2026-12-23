using nQodeAsingment.Models;

namespace nQodeAsingment.Interface
{
    public interface IAiService
    {
        Task<AIAnalysis?> AnalyzeExpenseAsync(ExpenseClaim claim, CancellationToken cancellationToken = default);

    }
}
