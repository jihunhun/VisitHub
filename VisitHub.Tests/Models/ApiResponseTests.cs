using VisitHub.Models;

namespace VisitHub.Tests.Models;

public class ApiResponseTests
{
    [Fact]
    public void Success_HasCode0000AndIsSuccess()
    {
        var r = ApiResponse.Success();
        Assert.Equal("0000", r.ErrorCode);
        Assert.True(r.IsSuccess);
    }

    [Fact]
    public void Fail_KeepsCodeAndMessage()
    {
        var r = ApiResponse.Fail(ErrorCodes.NotFound, "없음");
        Assert.False(r.IsSuccess);
        Assert.Equal("1002", r.ErrorCode);
        Assert.Equal("없음", r.Message);
    }

    [Fact]
    public void GenericSuccess_CarriesData()
    {
        var r = ApiResponse<int>.Success(42);
        Assert.True(r.IsSuccess);
        Assert.Equal(42, r.Data);
    }

    [Fact]
    public void GenericFail_FromNonGeneric_CopiesCodeAndMessage_DataDefault()
    {
        var source = ApiResponse.Fail(ErrorCodes.InvalidInput, "연락처 오류");
        var r = ApiResponse<int>.Fail(source);
        Assert.Equal("1001", r.ErrorCode);
        Assert.Equal("연락처 오류", r.Message);
        Assert.Equal(0, r.Data);
    }
}
