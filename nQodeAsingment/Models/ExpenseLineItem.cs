using System.ComponentModel.DataAnnotations;
using nQodeAsingment.Enums;

namespace nQodeAsingment.Models;

public sealed class ExpenseLineItem
{
    [Required]
    public required string Description { get; init; }
    [EnumDataType(typeof(ExpenseCategory))]
    public required ExpenseCategory Category { get; init; }
    public required decimal AmountEur { get; init; }
}
