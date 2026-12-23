using System.ComponentModel.DataAnnotations;
using nQodeAsingment.Enums;

namespace nQodeAsingment.Models;

public sealed class AIAnalysis
{
    [EnumDataType(typeof(ExpenseCategory))]
    public required ExpenseCategory Category { get; init; }
    public required decimal? DocumentAmountEur { get; init; }
    public required string? Vendor { get; init; }
    public required string? DocumentNumber { get; init; }
    public required string? DocumentDate { get; init; }
    [Required]
    public required List<ExpenseLineItem> Items { get; init; }
    [EnumDataType(typeof(TransportType))]
    public required TransportType TransportType { get; init; }
    [Range(1, int.MaxValue)]
    public required int? Nights { get; init; }
    public required bool IsClientMeal { get; init; }
    public required string? ClientName { get; init; }
    public required bool ContainsAlcohol { get; init; }
    public required bool IsPersonalExpense { get; init; }
    public required bool HasClearBusinessPurpose { get; init; }
    public required bool IsCreditNote { get; init; }
    [Required]
    public required string Evidence { get; init; }
    public required string? Uncertainty { get; init; }
}
