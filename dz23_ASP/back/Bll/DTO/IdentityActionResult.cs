using System;
using System.Collections.Generic;
using System.Text;

namespace Bll.DTO
{
    public class IdentityActionResult<T>
    {
        public bool Succeeded { get; set; }
        public int StatusCode { get; set; }
        public string Message { get; set; } = string.Empty;
        public List<string> Errors { get; set; } = new();
        public T? Data { get; set; }

        public static IdentityActionResult<T> Ok(T data, string message = "", int statusCode = 200) =>
            new() { Succeeded = true, StatusCode = statusCode, Message = message, Data = data };

        public static IdentityActionResult<T> Fail(int statusCode, string message, IEnumerable<string>? errors = null) =>
            new() { Succeeded = false, StatusCode = statusCode, Message = message, Errors = errors?.ToList() ?? new() };
    }
}
