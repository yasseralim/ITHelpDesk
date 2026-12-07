namespace IThelp.ViewModels;

public class ServiceResult
{
    public bool Succeeded { get; init; }
    public string? ErrorMessage { get; init; }
    public string? ErrorCode { get; init; }

    public static ServiceResult Ok() => new() { Succeeded = true };
    public static ServiceResult Fail(string message, string? code = null) => new() { Succeeded = false, ErrorMessage = message, ErrorCode = code };
}

public class ServiceResult<T> : ServiceResult
{
    public T? Data { get; init; }

    public static ServiceResult<T> Ok(T data) => new() { Succeeded = true, Data = data };
    public new static ServiceResult<T> Fail(string message, string? code = null) => new() { Succeeded = false, ErrorMessage = message, ErrorCode = code };
}

public class PagedResult<T>
{
    public List<T> Items { get; set; } = new();
    public int TotalCount { get; set; }
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 15;
    public int TotalPages => PageSize > 0 ? (int)Math.Ceiling(TotalCount / (double)PageSize) : 0;
}
