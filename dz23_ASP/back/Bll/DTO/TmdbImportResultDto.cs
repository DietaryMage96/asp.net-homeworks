using BLL.DTO;
using System;
using System.Collections.Generic;
using System.Text;

namespace Bll.DTO
{
    public class TmdbImportResultDto
    {
        public bool AlreadyImported { get; set; }
        public MovieDto Movie { get; set; } = null!;
    }
}
