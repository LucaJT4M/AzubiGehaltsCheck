namespace AzubiGehaltsCheck.Domain.Entities
{
    public class Result
    {
        public int Id { get; set; } // PK
        public required string UserId { get; set; } // FK von User
        public DateTime CreatedAt { get; set; }
        public required string Inputs { get; set; } // Eingaben von der Suche für einen User in JSON
        public required string SearchOutputs { get; set; }  // Ausgaben der Suche für einen User in JSON
    }
}