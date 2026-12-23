using nQodeAsingment.Models;

namespace nQodeAsingment.Interface
{
    public interface IExpenseDecisionService
    {
        ExpenseResult MakeDecision(ExpenseClaim claim, AIAnalysis? analysis, bool isDuplicate);
    }
}
