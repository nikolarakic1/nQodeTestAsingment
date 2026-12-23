using System.Text.Json.Serialization;

namespace nQodeAsingment.Enums;

[JsonConverter(typeof(JsonStringEnumConverter<ExpenseCategory>))]
public enum ExpenseCategory
{
    Meal,
    Transport,
    Accommodation,
    Equipment,
    Software,
    Services,
    Other
}
