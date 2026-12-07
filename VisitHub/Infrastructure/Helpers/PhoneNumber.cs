using VisitHub.Models;

namespace VisitHub.Infrastructure.Helpers;

/// <summary>
/// 전화번호 형식 헬퍼.
/// 숫자만 추출해서 10~11자리이면 000-0000-0000(10자리는 000-000-0000) 형식으로 맞춘다.
/// 화면 입력(input-helpers.js의 data-phone)과 같은 규칙을 사용한다.
/// </summary>
public static class PhoneNumber
{
    /// <summary>화면 모델 검증용 정규식 (선택 항목은 빈 값 허용)</summary>
    public const string Pattern = @"^\d{3}-\d{3,4}-\d{4}$";

    public const string InvalidMessage = "연락처는 000-0000-0000 형식으로 입력해주세요.";

    /// <summary>
    /// 형식 변환. 빈 값은 null, 변환할 수 없는 번호는 null 반환.
    /// </summary>
    public static string? TryFormat(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;

        var digits = new string(value.Where(char.IsAsciiDigit).ToArray());

        return digits.Length switch
        {
            11 => $"{digits[..3]}-{digits[3..7]}-{digits[7..]}",
            10 => $"{digits[..3]}-{digits[3..6]}-{digits[6..]}",
            _ => null
        };
    }

    /// <summary>
    /// 저장 직전 정리. 빈 값은 null, 변환할 수 없는 번호는 InvalidOperationException.
    /// </summary>
    public static string? Normalize(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;

        return TryFormat(value) ?? throw new InvalidOperationException($"올바르지 않은 연락처입니다. ({value})");
    }

    /// <summary>
    /// 저장 직전 정리 (결과 반환). 빈 값은 성공(null), 변환할 수 없는 번호는 입력값 오류(1001).
    /// </summary>
    public static ApiResponse<string?> TryNormalize(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return ApiResponse<string?>.Success(null);

        return TryFormat(value) is { } formatted
            ? ApiResponse<string?>.Success(formatted)
            : ApiResponse<string?>.Fail(ErrorCodes.InvalidInput, $"올바르지 않은 연락처입니다. ({value})");
    }

    /// <summary>
    /// 폼에 불러올 때 정리. 변환할 수 있으면 형식을 맞추고, 아니면 원래 값을 그대로 돌려준다.
    /// (DB에 하이픈 없이 저장된 기존 번호 대응)
    /// </summary>
    public static string ForDisplay(string? value)
        => TryFormat(value) ?? value ?? string.Empty;
}
