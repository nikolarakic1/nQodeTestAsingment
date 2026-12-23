using nQodeAsingment.Models;

namespace nQodeAsingment.Interface
{
    public interface IExpenseProcessingService
    {
        public Task<IReadOnlyList<ExpenseResult>> ProcessExpensesAsync(CancellationToken cancellationToken = default);
    }
}
