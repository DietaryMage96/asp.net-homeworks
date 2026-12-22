
using System.ComponentModel.DataAnnotations;

namespace less10.Contracts
{
    public class CreateMovieSessionRequest
    {
        [Range(1, int.MaxValue, ErrorMessage = "Valid movie id is required.")]
        public int MovieId { get; set; }

        [Required(ErrorMessage = "Start date and time are required.")]
        public DateTime StartsAt { get; set; }

        [Required(ErrorMessage = "Hall name is required.")]
        [MaxLength(100, ErrorMessage = "Hall name must not exceed 100 characters.")]
        public string HallName { get; set; } = string.Empty;

        [Range(typeof(decimal), "0", "100000", ParseLimitsInInvariantCulture = true, ErrorMessage = "Price cannot be negative.")]
        public decimal Price { get; set; }

        [Range(0, 10000, ErrorMessage = "Available seats cannot be negative.")]
        public int AvailableSeats { get; set; }
    }
}
