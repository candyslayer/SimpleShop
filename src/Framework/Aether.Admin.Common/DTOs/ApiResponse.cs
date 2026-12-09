namespace Aether.Common.DTOs;

public sealed record ApiResponse<T>(int Code, string Message, T? Data);
public sealed record Page<T>(List<T> Items, long Total, int PageNumber, int PageSize);
