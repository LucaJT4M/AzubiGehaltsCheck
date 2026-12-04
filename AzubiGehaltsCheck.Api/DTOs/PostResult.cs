using System.ComponentModel.DataAnnotations;
using AzubiGehaltsCheck.Api.Validation;

namespace AzubiGehaltsCheck.Api.DTOs
{
    public class PostResult
    {
        [Required, StringLength(10_000), JsonPayload]
        public required string Inputs { get; set; }
        [Required, StringLength(10_000), JsonPayload]
        public required string SearchOutputs { get; set; }
    }
}
