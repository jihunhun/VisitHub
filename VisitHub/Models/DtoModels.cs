namespace VisitHub.Models;

/// <summary>서비스에서 사용하는 사용자 정보 DTO</summary>
public class UserDto
{
    public int UserId { get; set; }
    public string LoginId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? Mobile { get; set; }
    public string GradeCode { get; set; } = "USER";
    public string GradeName { get; set; } = "일반 유저";
    public bool EmailVerified { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime? LastLoginAt { get; set; }
    public DateTime InsertDate { get; set; }
    public DateOnly? BirthDate { get; set; }
}

/// <summary>서비스에서 사용하는 방문 신청 정보 DTO</summary>
public class VisitReserveDto
{
    public int VisitReserveId { get; set; }
    public int? ApplicantUserId { get; set; }
    public string? ApplicantName { get; set; }  // User.Name 또는 GuestName
    public string? Purpose { get; set; }
    public string? VisitLocation { get; set; }
    public DateTime StartVisitDate { get; set; }
    public DateTime EndVisitDate { get; set; }
    public string StatusCode { get; set; } = "PENDING";
    public int CurrentApprovalStep { get; set; }
    public int RequiredApprovalCount { get; set; }
    public DateTime? ApprovedAt { get; set; }
    public DateTime? RejectedAt { get; set; }
    public string? RejectReason { get; set; }
    public DateTime? CompletedAt { get; set; }
    public string? GuestName { get; set; }
    public string? GuestEmail { get; set; }
    public string? GuestMobile { get; set; }
    public DateTime InsertDate { get; set; }
    public List<VisitorDto> Visitors { get; set; } = new();
    public List<ApprovalStepDto> Approvals { get; set; } = new();
}

/// <summary>방문자 정보 DTO</summary>
public class VisitorDto
{
    public int VisitorId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? Mobile { get; set; }
    public int VisitorTypeId { get; set; } 
    public string VisitorTypeName { get; set; } = "일반방문";
    public bool IsPrimary { get; set; }
}

/// <summary>결재 단계 정보 DTO</summary>
public class ApprovalStepDto
{
    public int VisitApprovalId { get; set; }
    public int VisitReserveId { get; set; }
    public int StepOrder { get; set; }
    public int ApproverUserId { get; set; }
    public string ApproverName { get; set; } = string.Empty;
    public string DecisionCode { get; set; } = "PENDING";
    public string? Comment { get; set; }
    public DateTime? DecidedAt { get; set; }
}

/// <summary>결재라인 단계 DTO</summary>
public class ApprovalLineDto
{
    public int ApprovalLineId { get; set; }
    public int StepOrder { get; set; }
    public int UserId { get; set; }
    public string UserName { get; set; } = string.Empty;
    public string UserLoginId { get; set; } = string.Empty;
    public string UserEmail { get; set; } = string.Empty;
    public string GradeCode { get; set; } = "ADMIN";
    public bool IsActive { get; set; } = true;
}

/// <summary>로그인 결과 DTO</summary>
public class LoginResult
{
    public bool IsSuccess { get; set; }
    public string? ErrorMessage { get; set; }
    public UserDto? User { get; set; }
}

/// <summary>방문자 유형 DTO</summary>
public class VisitorTypeDto
{
    public int VisitorTypeId { get; set; }
    public string TypeName { get; set; } = string.Empty;
}
