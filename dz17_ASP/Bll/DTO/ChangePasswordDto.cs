using System;
using System.Collections.Generic;
using System.Text;

namespace Bll.DTO
{
    public class ChangePasswordDto
    {
        public string CurrentPassword { get; set; } = string.Empty;
        public string NewPassword { get; set; } = string.Empty;
    }
}
