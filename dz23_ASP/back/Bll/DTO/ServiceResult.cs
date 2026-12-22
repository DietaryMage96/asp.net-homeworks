using System;
using System.Collections.Generic;
using System.Text;

namespace Bll.DTO
{
    public class ServiceResult<T>
    {
        public bool Succeeded { get; set; }
        public int StatusCode { get; set; }
        public string Message { get; set; } = string.Empty;
        public T? Data { get; set; }

        public static ServiceResult<T> Ok(T data, string message = "", int statusCode = 200)
            => new() { Succeeded = true, StatusCode = statusCode, Message = message, Data = data };

        public static ServiceResult<T> Fail(int statusCode, string message)
            => new() { Succeeded = false, StatusCode = statusCode, Message = message };
    }
}
