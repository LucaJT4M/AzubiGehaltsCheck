using AzubiGehaltsCheck.Domain.Check;

namespace AzubiGehaltsCheck.Domain.Entities
{
    public class Profile
    {
        public int Id { get; set; }
        public required string UserId { get; set; } // FK -> AspNetUsers.Id (string)
        public int YearBorn { get; set; }
        public TrainingType TrainingType { get; set; }
        public decimal GrossSalary { get; set; }
        public bool LivesWithParents { get; set; }
        public decimal CommuteKm { get; set; }
        public bool PreviousQualification { get; set; }
        public bool IsMarried { get; set; }
        public bool ChildrenInHousehold { get; set; }
    }
}