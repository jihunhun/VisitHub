namespace VisitHub.Models;

/// <summary>
/// 데이터 없이 성공 또는 실패를 반환하는 서비스 결과.
/// 업무 오류는 예외 대신 이 결과로 전달하고, 호출부는 IsSuccess로 분기한다.
/// </summary>
public class ApiResponse
{
    /// <summary>에러 코드 (ErrorCodes, 성공은 "0000")</summary>
    public string ErrorCode { get; init; } = ErrorCodes.Success;

    /// <summary>메시지 (실패 시 화면에 그대로 표시할 수 있는 문구)</summary>
    public string Message { get; init; } = "Success";

    /// <summary>성공 여부</summary>
    public bool IsSuccess => ErrorCode == ErrorCodes.Success;

    /// <summary>성공 결과 생성</summary>
    public static ApiResponse Success(string message = "Success")
        => new() { ErrorCode = ErrorCodes.Success, Message = message };

    /// <summary>실패 결과 생성</summary>
    public static ApiResponse Fail(string errorCode, string message)
        => new() { ErrorCode = errorCode, Message = message };
}

/// <summary>
/// 데이터를 함께 반환하는 서비스 결과.
/// 에러코드가 사라지지 않도록 T로의 암시적 변환은 제공하지 않는다. (IsSuccess 확인 후 Data 사용)
/// </summary>
public class ApiResponse<T> : ApiResponse
{
    /// <summary>데이터 (실패 시 default)</summary>
    public T? Data { get; init; }

    /// <summary>성공 결과 생성</summary>
    public static ApiResponse<T> Success(T? data, string message = "Success")
        => new() { ErrorCode = ErrorCodes.Success, Message = message, Data = data };

    /// <summary>실패 결과 생성</summary>
    public new static ApiResponse<T> Fail(string errorCode, string message)
        => new() { ErrorCode = errorCode, Message = message };

    /// <summary>다른 실패 결과의 코드·메시지를 그대로 옮긴 실패 결과 생성</summary>
    public static ApiResponse<T> Fail(ApiResponse failed)
        => new() { ErrorCode = failed.ErrorCode, Message = failed.Message };
}
