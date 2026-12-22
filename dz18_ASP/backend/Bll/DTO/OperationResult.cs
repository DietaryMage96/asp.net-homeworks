using System;
using System.Collections.Generic;
using System.Text;

namespace Bll.DTO
{
    public class OperationResult<T>
    {
        public bool Success { get; set; }
        public int StatusCode { get; set; }
        public string Message { get; set; } = string.Empty;
        public T? Data { get; set; }

        public static OperationResult<T> Ok(T data, string message = "Success") =>
            new() { Success = true, StatusCode = 200, Message = message, Data = data };

        public static OperationResult<T> Fail(int statusCode, string message) =>
            new() { Success = false, StatusCode = statusCode, Message = message };
    }
}
