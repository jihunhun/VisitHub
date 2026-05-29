using System;
using System.Collections.Generic;

namespace VisitHub.Infrastructure.Data.Entities;

public partial class User
{
    public int UserId { get; set; }

    public string? LoginId { get; set; }

    public string? PasswordHash { get; set; }

    public string Name { get; set; } = null!;

    public DateOnly? BirthDate { get; set; }

    public string? Mobile { get; set; }

    public string? Email { get; set; }

    public bool EmailVerified { get; set; }

    public int GradeId { get; set; }

    public bool IsActive { get; set; }

    public DateTime? LastLoginAt { get; set; }

    public string? LastLoginIp { get; set; }

    public DateTime? PasswordChangeDate { get; set; }

    public DateTime InsertDate { get; set; }

    public DateTime? UpdateDate { get; set; }

    public string? UpdateIp { get; set; }

    public virtual ICollection<ApprovalLine> ApprovalLines { get; set; } = new List<ApprovalLine>();

    public virtual ICollection<EmailVerification> EmailVerifications { get; set; } = new List<EmailVerification>();

    public virtual Grade Grade { get; set; } = null!;

    public virtual ICollection<UserAuthProvider> UserAuthProviders { get; set; } = new List<UserAuthProvider>();

    public virtual ICollection<UserSession> UserSessions { get; set; } = new List<UserSession>();

    public virtual ICollection<VisitApproval> VisitApprovals { get; set; } = new List<VisitApproval>();

    public virtual ICollection<VisitReserve> VisitReserveApplicantUsers { get; set; } = new List<VisitReserve>();

    public virtual ICollection<VisitReserve> VisitReserveRejectedByUsers { get; set; } = new List<VisitReserve>();

    public virtual Visitor? Visitor { get; set; }
}
