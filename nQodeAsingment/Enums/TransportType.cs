using System.Text.Json.Serialization;

namespace nQodeAsingment.Enums;

[JsonConverter(typeof(JsonStringEnumConverter<TransportType>))]
public enum TransportType
{
    NotApplicable,
    PublicTransport,
    Taxi,
    Other,
    Unknown
}
