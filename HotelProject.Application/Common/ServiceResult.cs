using System;
using System.Collections.Generic;
using System.Text;

namespace HotelProject.Application.Common;

public enum ServiceErrorType
{
    None = 0,
    Validation = 1,
    NotFound = 2,
    Forbidden = 3,
    Conflict = 4
}

public class ServiceResult
{
    public bool Succeeded { get; protected set; }
    public string? ErrorMessage { get; protected set; }
    public ServiceErrorType ErrorType { get; protected set; }

    public static ServiceResult Success() => new() { Succeeded = true };

    public static ServiceResult Failure(string message, ServiceErrorType errorType = ServiceErrorType.Validation) => new()
    {
        Succeeded = false,
        ErrorMessage = message,
        ErrorType = errorType
    };

    public static ServiceResult NotFound(string message) => Failure(message, ServiceErrorType.NotFound);
    public static ServiceResult Forbidden(string message) => Failure(message, ServiceErrorType.Forbidden);
    public static ServiceResult Conflict(string message) => Failure(message, ServiceErrorType.Conflict);
}

public class ServiceResult<T> : ServiceResult
{
    public T? Data { get; private set; }

    public static ServiceResult<T> Success(T data) => new()
    {
        Succeeded = true,
        Data = data
    };

    public new static ServiceResult<T> Failure(string message, ServiceErrorType errorType = ServiceErrorType.Validation) => new()
    {
        Succeeded = false,
        ErrorMessage = message,
        ErrorType = errorType
    };

    public new static ServiceResult<T> NotFound(string message) => Failure(message, ServiceErrorType.NotFound);
    public new static ServiceResult<T> Forbidden(string message) => Failure(message, ServiceErrorType.Forbidden);
    public new static ServiceResult<T> Conflict(string message) => Failure(message, ServiceErrorType.Conflict);
}
