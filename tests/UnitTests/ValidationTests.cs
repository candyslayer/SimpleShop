using Aether.Common.Exceptions;
using Aether.Common.Validation;

namespace Aether.UnitTests;

public class ValidationTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Text_WhenNullOrWhitespace_ThrowsAppException(string? value)
    {
        var ex = Assert.Throws<AppException>(() => Validation.Text(value, 10, "testField"));
        Assert.Equal(400, ex.Status);
    }

    [Fact]
    public void Text_WhenExceedsMaxLength_ThrowsAppException()
    {
        var ex = Assert.Throws<AppException>(() => Validation.Text("123456", 5, "testField"));
        Assert.Equal(400, ex.Status);
    }

    [Fact]
    public void Text_WhenContainsControlCharacter_ThrowsAppException()
    {
        var ex = Assert.Throws<AppException>(() => Validation.Text("hello\0world", 20, "testField"));
        Assert.Equal(400, ex.Status);
    }

    [Fact]
    public void Text_WhenValid_DoesNotThrow()
    {
        Validation.Text("valid_text", 20, "testField");
    }

    [Fact]
    public void Ids_WhenNullOrContainsEmptyGuid_ThrowsAppException()
    {
        Assert.Throws<AppException>(() => Validation.Ids(null));
        Assert.Throws<AppException>(() => Validation.Ids([Guid.NewGuid(), Guid.Empty]));
    }

    [Fact]
    public void Ids_WhenContainsDuplicates_ThrowsAppException()
    {
        var id = Guid.NewGuid();
        Assert.Throws<AppException>(() => Validation.Ids([id, id]));
    }

    [Fact]
    public void Ids_WhenValid_DoesNotThrow()
    {
        Validation.Ids([Guid.NewGuid(), Guid.NewGuid()]);
    }

    [Theory]
    [InlineData(0, 10)]
    [InlineData(100001, 10)]
    [InlineData(1, 0)]
    [InlineData(1, 101)]
    public void Paging_WhenOutOfRange_ThrowsAppException(int page, int size)
    {
        var ex = Assert.Throws<AppException>(() => Validation.Paging(page, size));
        Assert.Equal(400, ex.Status);
    }

    [Fact]
    public void Paging_WhenValid_DoesNotThrow()
    {
        Validation.Paging(1, 20);
        Validation.Paging(1000, 100);
    }
}
