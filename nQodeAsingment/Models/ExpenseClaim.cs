using System.ComponentModel.DataAnnotations;
namespace nQodeAsingment.Models;

public sealed class ExpenseClaim
{
    [Range(1, int.MaxValue)]
    public required int Id { get; init; }
    [Required]
    public required string Employee { get; init; }
    public required DateOnly SubmittedDate { get; init; }
    public required decimal AmountEur { get; init; }
    [Required]
    public required string Description { get; init; }
    [Required]
    public required string Document { get; init; }
}
