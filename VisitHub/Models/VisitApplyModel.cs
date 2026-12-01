using System.ComponentModel.DataAnnotations;

namespace VisitHub.Models;

/// <summary>방문 신청 폼 바인딩 모델</summary>
public class VisitApplyModel
{
    [Required(ErrorMessage = "방문 목적을 입력해주세요.")]
    [MaxLength(200)]
    public string Purpose { get; set; } = string.Empty;

    [Required(ErrorMessage = "방문 장소를 입력해주세요.")]
    [MaxLength(100)]
    public string VisitLocation { get; set; } = string.Empty;

    /// <summary>방문 시작일시 (기본값: 현재 시각 기준 다음 정각, 미지정 시 0001년으로 표시되는 문제 방지)</summary>
    [Required(ErrorMessage = "방문 시작일을 선택해주세요.")]
    public DateTime StartVisitDate { get; set; } = NextHour();

    /// <summary>방문 종료일시 (기본값: 시작일시 + 1시간)</summary>
    [Required(ErrorMessage = "방문 종료일을 선택해주세요.")]
    public DateTime EndVisitDate { get; set; } = NextHour().AddHours(1);

    /// <summary>현재 시각 기준 다음 정각 (예: 14:25 → 15:00)</summary>
    private static DateTime NextHour()
    {
        var now = DateTime.Now;
        return new DateTime(now.Year, now.Month, now.Day, now.Hour, 0, 0).AddHours(1);
    }

    /// <summary>방문자 목록 (최소 1명 이상)</summary>
    public List<VisitorInputModel> Visitors { get; set; } = new() { new VisitorInputModel() };

    /// <summary>기존 DRAFT 데이터 수정 시 사용할 신청 ID</summary>
    public int? ReserveId { get; set; }
}

/// <summary>방문자 한 명에 대한 입력 모델</summary>
public class VisitorInputModel
{
    [Required(ErrorMessage = "방문자 이름을 입력해주세요.")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "연락처를 입력해주세요.")]
    public string Mobile { get; set; } = string.Empty;

    [Required(ErrorMessage = "이메일을 입력해주세요.")]
    [EmailAddress(ErrorMessage = "올바른 이메일 형식이 아닙니다.")]
    public string Email { get; set; } = string.Empty;

    /// <summary>방문자 유형 ID (1: 일반방문, 2: 협력업체, 3: 면접, 4: 납품)</summary>
    public int VisitorTypeId { get; set; } = 1;

    public DateOnly? BirthDate { get; set; }

    /// <summary>대표 방문자 여부 (첫 번째 방문자가 기본 대표)</summary>
    public bool IsPrimary { get; set; }
}
