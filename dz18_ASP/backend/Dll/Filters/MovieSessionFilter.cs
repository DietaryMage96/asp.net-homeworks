using System;
using System.Collections.Generic;
using System.Text;

namespace Dll.Filters
{
    public class MovieSessionFilter
    {
        public DateTime? Date { get; set; }
        public decimal? MaxPrice { get; set; }
        public int? MovieId { get; set; }
        public bool IncludePast { get; set; } = false;
    }
}