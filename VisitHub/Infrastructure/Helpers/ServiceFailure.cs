using Microsoft.EntityFrameworkCore;
using VisitHub.Models;

namespace VisitHub.Infrastructure.Helpers;

/// <summary>
/// 서비스 메서드에서 예상하지 못한 예외를 실패 결과로 바꾸는 헬퍼.
/// 원본 예외는 반드시 로그로 남기고, 사용자에게는 기술 메시지 대신 일반 문구만 반환한다.
/// </summary>
public static class ServiceFailure
{
    /// <summary>예외 → 실패 결과 (DB 오류 9001, 그 외 9999)</summary>
    /// <param name="logger">서비스 로거</param>
    /// <param name="ex">발생한 예외</param>
    /// <param name="action">작업명 (예: "회원가입")</param>
    public static ApiResponse FromException(ILogger logger, Exception ex, string action)
    {
        var (code, message) = Describe(logger, ex, action);
        return ApiResponse.Fail(code, message);
    }

    /// <summary>예외 → 실패 결과 (DB 오류 9001, 그 외 9999)</summary>
    public static ApiResponse<T> FromException<T>(ILogger logger, Exception ex, string action)
    {
        var (code, message) = Describe(logger, ex, action);
        return ApiResponse<T>.Fail(code, message);
    }

    private static (string Code, string Message) Describe(ILogger logger, Exception ex, string action)
    {
        logger.LogError(ex, "{Action} 실패", action);

        return ex is DbUpdateException
            ? (ErrorCodes.DatabaseError, $"{action} 중 오류가 발생했습니다.")
            : (ErrorCodes.UnknownError, $"{action} 중 알 수 없는 오류가 발생했습니다.");
    }
}
