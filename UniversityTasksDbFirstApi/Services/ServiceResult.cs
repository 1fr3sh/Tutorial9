namespace UniversityTasksDbFirstApi.Services;

public enum ResultStatus
{
    Success,
    NotFound,
    Validation,
    Conflict
}

/// <summary>
/// Lightweight result wrapper so the service layer can express the business
/// outcome (success / not found / validation / conflict) and the controller
/// can translate it into the proper HTTP status code (200/201/204/400/404/409).
/// </summary>
public class ServiceResult<T>
{
    public ResultStatus Status { get; init; }
    public T? Value { get; init; }
    public string? Error { get; init; }

    public static ServiceResult<T> Ok(T value) =>
        new() { Status = ResultStatus.Success, Value = value };

    public static ServiceResult<T> NotFound(string error) =>
        new() { Status = ResultStatus.NotFound, Error = error };

    public static ServiceResult<T> Validation(string error) =>
        new() { Status = ResultStatus.Validation, Error = error };

    public static ServiceResult<T> Conflict(string error) =>
        new() { Status = ResultStatus.Conflict, Error = error };
}
