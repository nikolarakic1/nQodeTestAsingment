using nQodeAsingment.Enums;

namespace nQodeAsingment.Models;

public sealed class ExpenseResult
{
    public required int Id { get; init; }
    public required ExpenseCategory Category { get; init; }
    public required decimal AmountEur { get; init; }
    public required ExpenseDecision Decision { get; init; }
    public required string Reasoning { get; init; }
}
