using System;
using System.Collections.Generic;
using System.Text;

namespace Bll.DTO
{
    public class CreateMovieSessionDto
    {
        public int MovieId { get; set; }
        public DateTime StartsAt { get; set; }
        public string HallName { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public int AvailableSeats { get; set; }
    }
}
