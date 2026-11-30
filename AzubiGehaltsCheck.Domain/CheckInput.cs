namespace AzubiGehaltsCheck.Domain.Check;

/// Art der Ausbildung
public enum Ausbildungsart
{
    Betrieblich,
    Schulisch
}

/// Antworten aus dem Fragebogen
public record CheckEingaben(
    int Geburtsjahr,
    Ausbildungsart Ausbildungsart,
    decimal Bruttoverguetung,
    bool WohntBeiEltern,
    decimal ArbeitswegKm);