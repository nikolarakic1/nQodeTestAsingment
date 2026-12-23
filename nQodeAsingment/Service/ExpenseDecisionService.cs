using nQodeAsingment.Enums;
using nQodeAsingment.Interface;
using nQodeAsingment.Models;

namespace nQodeAsingment.Service
{
    public class ExpenseDecisionService : IExpenseDecisionService
    {
        private const decimal MealLimit = 30m;
        private const decimal ClientMealLimit = 80m;
        private const decimal AccommodationLimitPerNight = 120m;
        private const decimal PurchaseLimit = 200m;

        public ExpenseResult MakeDecision(ExpenseClaim claim, AIAnalysis? analysis, bool isDuplicate)
        {
            ArgumentNullException.ThrowIfNull(claim);
            if (analysis is null || analysis.DocumentAmountEur is null)
            {
                return CreateResult(
                    claim.Id,
                    ExpenseCategory.Other,
                    claim.AmountEur,
                    ExpenseDecision.MANUAL_REVIEW,
                    "Document analysis failed. Verify the original receipt and claimed amount.");
            }
            var amount = analysis.DocumentAmountEur.Value;
            var categoryTotals = analysis.Items
                .GroupBy(item => item.Category)
                .Select(group => new
                {
                    Category = group.Key,
                    Total = group.Sum(item => item.AmountEur)
                })
                .OrderByDescending(group => group.Total)
                .ToList();

            var dominantCategory = categoryTotals.FirstOrDefault();

            var category = dominantCategory?.Category ?? analysis.Category;
            if (isDuplicate)
            {
                return CreateResult(
                    claim.Id,
                    category,
                    amount,
                    ExpenseDecision.MANUAL_REVIEW,
                    "Duplicate document detected. Verify whether this expense has already been reimbursed.");
            }
            if (amount < 0 || analysis.IsCreditNote)
            {
                return CreateResult(
                    claim.Id,
                    category,
                    amount,
                    ExpenseDecision.MANUAL_REVIEW,
                    "Credit note detected. Verify the refund against the original expense.");
            }
            if (Math.Round(amount, 2, MidpointRounding.AwayFromZero) !=
                Math.Round(claim.AmountEur, 2, MidpointRounding.AwayFromZero))
            {
                return CreateResult(
                    claim.Id,
                    category,
                    amount,
                    ExpenseDecision.MANUAL_REVIEW,
                    FormattableString.Invariant(
                        $"Claimed amount is {claim.AmountEur:F2} EUR, but the document shows {amount:F2} EUR. Verify the discrepancy."));
            }
            if (analysis.ContainsAlcohol)
            {
                return CreateResult(
                    claim.Id,
                    category,
                    amount,
                    ExpenseDecision.REJECTED,
                    "The receipt contains alcohol, which is not reimbursable under company policy.");
            }
            if (analysis.IsPersonalExpense)
            {
                return CreateResult(
                    claim.Id,
                    category,
                    amount,
                    ExpenseDecision.REJECTED,
                    "The documented purchase is a personal expense and is not eligible for reimbursement.");
            }
            if (!analysis.HasClearBusinessPurpose)
            {
                return CreateResult(
                    claim.Id,
                    category,
                    amount,
                    ExpenseDecision.MANUAL_REVIEW,
                    "The business purpose is unclear. Request additional justification from the employee.");
            }
            if (!string.IsNullOrWhiteSpace(analysis.Uncertainty))
            {
                return CreateResult(
                    claim.Id,
                    category,
                    amount,
                    ExpenseDecision.MANUAL_REVIEW,
                    $"Verify the following inconsistency: {analysis.Uncertainty}");
            }
            if (dominantCategory is null)
            {
                return CreateResult(
                    claim.Id,
                    category,
                    amount,
                    ExpenseDecision.MANUAL_REVIEW,
                    "No expense items were extracted. Verify the receipt manually.");
            }
            var itemsTotal = analysis.Items.Sum(item => item.AmountEur);

            if (Math.Abs(itemsTotal - amount) > 0.01m)
            {
                return CreateResult(
                    claim.Id,
                    category,
                    amount,
                    ExpenseDecision.MANUAL_REVIEW,
                    FormattableString.Invariant(
                        $"Extracted items total {itemsTotal:F2} EUR, but the document total is {amount:F2} EUR. Verify the receipt."));
            }
            var categoryAmount = dominantCategory.Total;
            switch (category)
            {
                case ExpenseCategory.Meal:

                    if (analysis.IsClientMeal &&
                        string.IsNullOrWhiteSpace(analysis.ClientName))
                    {
                        return CreateResult(
                            claim.Id,
                            category,
                            amount,
                            ExpenseDecision.MANUAL_REVIEW,
                            "Client name is missing. Verify the client meal documentation.");
                    }

                    var mealLimit = analysis.IsClientMeal
                        ? ClientMealLimit
                        : MealLimit;

                    if (categoryAmount > mealLimit)
                    {
                        return CreateResult(
                            claim.Id,
                            category,
                            amount,
                            ExpenseDecision.REJECTED,
                            $"Meal exceeds the allowed limit of {mealLimit} EUR.");
                    }

                    return CreateResult(
                        claim.Id,
                        category,
                        amount,
                        ExpenseDecision.APPROVED,
                        $"Meal is within the allowed limit of {mealLimit} EUR.");

                case ExpenseCategory.Transport:

                    if (analysis.TransportType == TransportType.PublicTransport)
                    {
                        return CreateResult(
                            claim.Id,
                            category,
                            amount,
                            ExpenseDecision.APPROVED,
                            "Public transportation is covered by company policy.");
                    }

                    if (analysis.TransportType == TransportType.Taxi)
                    {
                        return CreateResult(
                            claim.Id,
                            category,
                            amount,
                            ExpenseDecision.APPROVED,
                            "Taxi travel has a documented business purpose.");
                    }

                    return CreateResult(
                        claim.Id,
                        category,
                        amount,
                        ExpenseDecision.MANUAL_REVIEW,
                        "Verify the transport type and reimbursement eligibility.");

                case ExpenseCategory.Accommodation:

                    if (analysis.Nights is null or <= 0)
                    {
                        return CreateResult(
                            claim.Id,
                            category,
                            amount,
                            ExpenseDecision.MANUAL_REVIEW,
                            "The number of nights is unclear. Verify the accommodation dates.");
                    }

                    var pricePerNight = categoryAmount / analysis.Nights.Value;

                    if (pricePerNight > AccommodationLimitPerNight)
                    {
                        return CreateResult(
                            claim.Id,
                            category,
                            amount,
                            ExpenseDecision.REJECTED,
                            FormattableString.Invariant(
                                $"Accommodation costs {pricePerNight:F2} EUR per night, exceeding the 120 EUR limit."));
                    }

                    return CreateResult(
                        claim.Id,
                        category,
                        amount,
                        ExpenseDecision.APPROVED,
                        FormattableString.Invariant(
                            $"Accommodation costs {pricePerNight:F2} EUR per night, within the allowed limit."));

                case ExpenseCategory.Equipment:
                case ExpenseCategory.Software:
                case ExpenseCategory.Services:
                    if (categoryAmount > PurchaseLimit)
                    {
                        return CreateResult(
                            claim.Id, category, amount, ExpenseDecision.MANUAL_REVIEW,
                            FormattableString.Invariant(
                                $"{category} costs {categoryAmount:F2} EUR, above the {PurchaseLimit} EUR limit. Verify purchase authorization."));
                    }

                    return CreateResult(
                        claim.Id, category, amount, ExpenseDecision.APPROVED,
                        FormattableString.Invariant(
                            $"{category} costs {categoryAmount:F2} EUR, within the {PurchaseLimit} EUR limit."));

                default:
                    return CreateResult(
                        claim.Id, category, amount, ExpenseDecision.MANUAL_REVIEW,
                        "No category-specific policy applies. Verify the expense category and reimbursement eligibility.");
            }
        }

        private static ExpenseResult CreateResult(
            int id,
            ExpenseCategory category,
            decimal amount,
            ExpenseDecision decision,
            string reasoning)
        {
            return new ExpenseResult
            {
                Id = id,
                Category = category,
                AmountEur = Math.Round(amount, 2, MidpointRounding.AwayFromZero),
                Decision = decision,
                Reasoning = reasoning
            };
        }
    }
}
