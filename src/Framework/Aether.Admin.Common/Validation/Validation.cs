using Aether.Common.Exceptions;

namespace Aether.Common.Validation;

public static class Validation
{
    public static void Text(string? value, int max, string field)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Length > max || value.Any(char.IsControl))
            throw new AppException(400, $"Invalid {field}.");
    }

    public static void Ids(Guid[]? ids)
    {
        if (ids is null || ids.Length > 500 || ids.Contains(Guid.Empty) || ids.Distinct().Count() != ids.Length)
            throw new AppException(400, "Invalid ID collection.");
    }

    public static void Paging(int page, int size)
    {
        if (page < 1 || page > 100000 || size < 1 || size > 100)
            throw new AppException(400, "Invalid pagination.");
    }
}
