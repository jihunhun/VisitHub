using VisitHub.Infrastructure.Helpers;

namespace VisitHub.Tests.Helpers;

public class PhoneNumberTests
{
    [Theory]
    [InlineData("01012345678", "010-1234-5678")]
    [InlineData("0311234567", "031-123-4567")]
    public void TryNormalize_Valid_ReturnsFormatted(string input, string expected)
        => Assert.Equal(expected, PhoneNumber.TryNormalize(input).Data);

    [Fact]
    public void TryNormalize_Empty_ReturnsSuccessNull()
    {
        var r = PhoneNumber.TryNormalize("  ");
        Assert.True(r.IsSuccess);
        Assert.Null(r.Data);
    }

    [Fact]
    public void TryNormalize_Invalid_Returns1001WithOriginalValue()
    {
        var r = PhoneNumber.TryNormalize("123");
        Assert.Equal("1001", r.ErrorCode);
        Assert.Equal("올바르지 않은 연락처입니다. (123)", r.Message);
    }
}
