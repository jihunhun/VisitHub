using VisitHub.Models;

namespace VisitHub.Services.Mock;

/// <summary>
/// 앱 전체에서 공유하는 정적 Mock 데이터 저장소.
/// 서비스들이 이 데이터를 읽고 수정한다.
/// 앱 재시작 시 초기화된다.
/// </summary>
public static class MockDatabase
{
    // ─── 사용자 ────────────────────────────────────────────────────────────────
    public static List<UserDto> Users { get; } = new()
    {
        new UserDto
        {
            UserId = 1,
            LoginId = "system",
            Name = "최고관리자",
            Email = "system@visithub.com",
            Mobile = "010-0000-0001",
            GradeCode = "SYSTEM_ADMIN",
            GradeName = "최고 관리자",
            EmailVerified = true,
            IsActive = true,
            LastLoginAt = DateTime.Now.AddHours(-2),
            InsertDate = new DateTime(2024, 1, 1),
        },
        new UserDto
        {
            UserId = 2,
            LoginId = "admin",
            Name = "김관리자",
            Email = "admin@visithub.com",
            Mobile = "010-0000-0002",
            GradeCode = "ADMIN",
            GradeName = "관리자",
            EmailVerified = true,
            IsActive = true,
            LastLoginAt = DateTime.Now.AddDays(-1),
            InsertDate = new DateTime(2024, 2, 1),
        },
        new UserDto
        {
            UserId = 3,
            LoginId = "user",
            Name = "이사용자",
            Email = "user@visithub.com",
            Mobile = "010-0000-0003",
            GradeCode = "USER",
            GradeName = "일반 유저",
            EmailVerified = true,
            IsActive = true,
            LastLoginAt = DateTime.Now.AddDays(-3),
            InsertDate = new DateTime(2024, 3, 1),
        },
        new UserDto
        {
            UserId = 4,
            LoginId = "park_admin",
            Name = "박부장",
            Email = "park@visithub.com",
            Mobile = "010-0000-0004",
            GradeCode = "ADMIN",
            GradeName = "관리자",
            EmailVerified = true,
            IsActive = true,
            LastLoginAt = DateTime.Now.AddDays(-5),
            InsertDate = new DateTime(2024, 4, 1),
        },
        new UserDto
        {
            UserId = 5,
            LoginId = "choi_user",
            Name = "최대리",
            Email = "choi@visithub.com",
            Mobile = "010-0000-0005",
            GradeCode = "USER",
            GradeName = "일반 유저",
            EmailVerified = false,
            IsActive = false,
            LastLoginAt = null,
            InsertDate = new DateTime(2024, 5, 1),
        },
    };

    // ─── 방문자 유형 ──────────────────────────────────────────────────────────
    public static List<VisitorTypeDto> VisitorTypes { get; } = new()
    {
        new VisitorTypeDto { VisitorTypeId = 1, TypeName = "일반방문" },
        new VisitorTypeDto { VisitorTypeId = 2, TypeName = "협력업체" },
        new VisitorTypeDto { VisitorTypeId = 3, TypeName = "면접" },
        new VisitorTypeDto { VisitorTypeId = 4, TypeName = "납품" },
    };

    // ─── 방문 신청 목록 ────────────────────────────────────────────────────────
    public static List<VisitReserveDto> VisitReserves { get; } = new()
    {
        new VisitReserveDto
        {
            VisitReserveId = 1,
            ApplicantUserId = 3,
            ApplicantName = "이사용자",
            Purpose = "신규 프로젝트 협의",
            VisitLocation = "본관 3층 회의실",
            StartVisitDate = DateTime.Now.AddDays(3),
            EndVisitDate = DateTime.Now.AddDays(3).AddHours(2),
            StatusCode = "PENDING",
            CurrentApprovalStep = 1,
            RequiredApprovalCount = 2,
            InsertDate = DateTime.Now.AddDays(-1),
            Visitors = new List<VisitorDto>
            {
                new VisitorDto { VisitorId = 1, Name = "홍길동", Email = "hong@example.com", Mobile = "010-1111-1111", VisitorTypeName = "협력업체", IsPrimary = true },
                new VisitorDto { VisitorId = 2, Name = "김철수", Email = "kim@example.com", Mobile = "010-2222-2222", VisitorTypeName = "협력업체", IsPrimary = false },
            },
            Approvals = new List<ApprovalStepDto>
            {
                new ApprovalStepDto { VisitApprovalId = 1, VisitReserveId = 1, StepOrder = 1, ApproverUserId = 2, ApproverName = "김관리자", DecisionCode = "PENDING" },
                new ApprovalStepDto { VisitApprovalId = 2, VisitReserveId = 1, StepOrder = 2, ApproverUserId = 4, ApproverName = "박부장", DecisionCode = "PENDING" },
            }
        },
        new VisitReserveDto
        {
            VisitReserveId = 2,
            ApplicantUserId = 3,
            ApplicantName = "이사용자",
            Purpose = "장비 납품 및 설치",
            VisitLocation = "서버실 B동",
            StartVisitDate = DateTime.Now.AddDays(-2),
            EndVisitDate = DateTime.Now.AddDays(-2).AddHours(4),
            StatusCode = "APPROVED",
            CurrentApprovalStep = 2,
            RequiredApprovalCount = 2,
            ApprovedAt = DateTime.Now.AddDays(-1),
            InsertDate = DateTime.Now.AddDays(-5),
            Visitors = new List<VisitorDto>
            {
                new VisitorDto { VisitorId = 3, Name = "이영희", Email = "lee@example.com", Mobile = "010-3333-3333", VisitorTypeName = "납품", IsPrimary = true },
            },
            Approvals = new List<ApprovalStepDto>
            {
                new ApprovalStepDto { VisitApprovalId = 3, VisitReserveId = 2, StepOrder = 1, ApproverUserId = 2, ApproverName = "김관리자", DecisionCode = "APPROVED", DecidedAt = DateTime.Now.AddDays(-3) },
                new ApprovalStepDto { VisitApprovalId = 4, VisitReserveId = 2, StepOrder = 2, ApproverUserId = 4, ApproverName = "박부장", DecisionCode = "APPROVED", DecidedAt = DateTime.Now.AddDays(-2), Comment = "이상 없음" },
            }
        },
        new VisitReserveDto
        {
            VisitReserveId = 3,
            ApplicantUserId = 3,
            ApplicantName = "이사용자",
            Purpose = "면접 진행",
            VisitLocation = "인사팀 면접실",
            StartVisitDate = DateTime.Now.AddDays(-7),
            EndVisitDate = DateTime.Now.AddDays(-7).AddHours(1),
            StatusCode = "REJECTED",
            CurrentApprovalStep = 1,
            RequiredApprovalCount = 1,
            RejectedAt = DateTime.Now.AddDays(-6),
            RejectReason = "해당 날짜 면접실 사용 불가",
            InsertDate = DateTime.Now.AddDays(-10),
            Visitors = new List<VisitorDto>
            {
                new VisitorDto { VisitorId = 4, Name = "박지성", Email = "park@example.com", Mobile = "010-4444-4444", VisitorTypeName = "면접", IsPrimary = true },
            },
            Approvals = new List<ApprovalStepDto>
            {
                new ApprovalStepDto { VisitApprovalId = 5, VisitReserveId = 3, StepOrder = 1, ApproverUserId = 2, ApproverName = "김관리자", DecisionCode = "REJECTED", DecidedAt = DateTime.Now.AddDays(-6), Comment = "해당 날짜 면접실 사용 불가" },
            }
        },
        new VisitReserveDto
        {
            VisitReserveId = 4,
            ApplicantUserId = null,
            ApplicantName = "김비회원",
            GuestName = "김비회원",
            GuestEmail = "guest@example.com",
            GuestMobile = "010-5555-5555",
            Purpose = "임원 미팅",
            VisitLocation = "임원실",
            StartVisitDate = DateTime.Now.AddDays(7),
            EndVisitDate = DateTime.Now.AddDays(7).AddHours(2),
            StatusCode = "PENDING",
            CurrentApprovalStep = 1,
            RequiredApprovalCount = 2,
            InsertDate = DateTime.Now.AddDays(-2),
            Visitors = new List<VisitorDto>
            {
                new VisitorDto { VisitorId = 5, Name = "김비회원", Email = "guest@example.com", Mobile = "010-5555-5555", VisitorTypeName = "일반방문", IsPrimary = true },
            },
            Approvals = new List<ApprovalStepDto>
            {
                new ApprovalStepDto { VisitApprovalId = 6, VisitReserveId = 4, StepOrder = 1, ApproverUserId = 2, ApproverName = "김관리자", DecisionCode = "PENDING" },
                new ApprovalStepDto { VisitApprovalId = 7, VisitReserveId = 4, StepOrder = 2, ApproverUserId = 4, ApproverName = "박부장", DecisionCode = "PENDING" },
            }
        },
        new VisitReserveDto
        {
            VisitReserveId = 5,
            ApplicantUserId = 3,
            ApplicantName = "이사용자",
            Purpose = "정기 점검",
            VisitLocation = "1공장 생산라인",
            StartVisitDate = DateTime.Now.AddDays(-30),
            EndVisitDate = DateTime.Now.AddDays(-30).AddHours(8),
            StatusCode = "COMPLETED",
            CurrentApprovalStep = 1,
            RequiredApprovalCount = 1,
            ApprovedAt = DateTime.Now.AddDays(-32),
            CompletedAt = DateTime.Now.AddDays(-29),
            InsertDate = DateTime.Now.AddDays(-35),
            Visitors = new List<VisitorDto>
            {
                new VisitorDto { VisitorId = 6, Name = "정점검", Email = "check@example.com", Mobile = "010-6666-6666", VisitorTypeName = "협력업체", IsPrimary = true },
            },
            Approvals = new List<ApprovalStepDto>
            {
                new ApprovalStepDto { VisitApprovalId = 8, VisitReserveId = 5, StepOrder = 1, ApproverUserId = 2, ApproverName = "김관리자", DecisionCode = "APPROVED", DecidedAt = DateTime.Now.AddDays(-32) },
            }
        },
        new VisitReserveDto
        {
            VisitReserveId = 6,
            ApplicantUserId = 3,
            ApplicantName = "이사용자",
            Purpose = "계약서 서명",
            VisitLocation = "법무팀 사무실",
            StartVisitDate = DateTime.Now.AddDays(1),
            EndVisitDate = DateTime.Now.AddDays(1).AddHours(1),
            StatusCode = "DRAFT",
            CurrentApprovalStep = 0,
            RequiredApprovalCount = 0,
            InsertDate = DateTime.Now.AddHours(-3),
            Visitors = new List<VisitorDto>(),
            Approvals = new List<ApprovalStepDto>()
        },
        new VisitReserveDto
        {
            VisitReserveId = 7,
            ApplicantUserId = null,
            ApplicantName = "이비회원",
            GuestName = "이비회원",
            GuestEmail = "guest2@example.com",
            GuestMobile = "010-7777-7777",
            Purpose = "시설 견학",
            VisitLocation = "홍보관",
            StartVisitDate = DateTime.Now.AddDays(14),
            EndVisitDate = DateTime.Now.AddDays(14).AddHours(2),
            StatusCode = "APPROVED",
            CurrentApprovalStep = 1,
            RequiredApprovalCount = 1,
            ApprovedAt = DateTime.Now.AddDays(-1),
            InsertDate = DateTime.Now.AddDays(-3),
            Visitors = new List<VisitorDto>
            {
                new VisitorDto { VisitorId = 7, Name = "이비회원", Email = "guest2@example.com", Mobile = "010-7777-7777", VisitorTypeName = "일반방문", IsPrimary = true },
            },
            Approvals = new List<ApprovalStepDto>
            {
                new ApprovalStepDto { VisitApprovalId = 9, VisitReserveId = 7, StepOrder = 1, ApproverUserId = 2, ApproverName = "김관리자", DecisionCode = "APPROVED", DecidedAt = DateTime.Now.AddDays(-1) },
            }
        },
        new VisitReserveDto
        {
            VisitReserveId = 8,
            ApplicantUserId = 5,
            ApplicantName = "최대리",
            Purpose = "교육 참석",
            VisitLocation = "교육장 2층",
            StartVisitDate = DateTime.Now.AddDays(10),
            EndVisitDate = DateTime.Now.AddDays(10).AddHours(6),
            StatusCode = "PENDING",
            CurrentApprovalStep = 1,
            RequiredApprovalCount = 1,
            InsertDate = DateTime.Now.AddDays(-1),
            Visitors = new List<VisitorDto>
            {
                new VisitorDto { VisitorId = 8, Name = "강교육", Email = "kang@example.com", Mobile = "010-8888-8888", VisitorTypeName = "일반방문", IsPrimary = true },
            },
            Approvals = new List<ApprovalStepDto>
            {
                new ApprovalStepDto { VisitApprovalId = 10, VisitReserveId = 8, StepOrder = 1, ApproverUserId = 2, ApproverName = "김관리자", DecisionCode = "PENDING" },
            }
        },
    };

    // ─── 결재라인 ──────────────────────────────────────────────────────────────
    public static List<ApprovalLineDto> ApprovalLines { get; } = new()
    {
        new ApprovalLineDto
        {
            ApprovalLineId = 1,
            StepOrder = 1,
            UserId = 2,
            UserName = "김관리자",
            UserLoginId = "admin",
            UserEmail = "admin@visithub.com",
            GradeCode = "ADMIN",
            IsActive = true
        },
        new ApprovalLineDto
        {
            ApprovalLineId = 2,
            StepOrder = 2,
            UserId = 4,
            UserName = "박부장",
            UserLoginId = "park_admin",
            UserEmail = "park@visithub.com",
            GradeCode = "ADMIN",
            IsActive = true
        },
    };
}
