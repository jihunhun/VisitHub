using System;
using System.Collections.Generic;

namespace VisitHub.Infrastructure.Data.Entities;

public partial class VisitReserve
{
    public int VisitReserveId { get; set; }

    public int? ApplicantUserId { get; set; }

    public string? Purpose { get; set; }

    public string? VisitLocation { get; set; }

    public DateTime StartVisitDate { get; set; }

    public DateTime EndVisitDate { get; set; }

    public string StatusCode { get; set; } = null!;

    public int CurrentApprovalStep { get; set; }

    public int RequiredApprovalCount { get; set; }

    public DateTime? ApprovedAt { get; set; }

    public DateTime? RejectedAt { get; set; }

    public int? RejectedByUserId { get; set; }

    public string? RejectReason { get; set; }

    public DateTime? CompletedAt { get; set; }

    public string? GuestName { get; set; }

    public string? GuestEmail { get; set; }

    public string? GuestMobile { get; set; }

    public string? GuestAccessTokenHash { get; set; }

    public DateTime? GuestTokenExpiresAt { get; set; }

    public DateTime InsertDate { get; set; }

    public DateTime? UpdateDate { get; set; }

    public string? UpdateIp { get; set; }

    public virtual User? ApplicantUser { get; set; }

    public virtual ICollection<EmailVerification> EmailVerifications { get; set; } = new List<EmailVerification>();

    public virtual User? RejectedByUser { get; set; }

    public virtual ICollection<VisitApproval> VisitApprovals { get; set; } = new List<VisitApproval>();

    public virtual ICollection<VisitReserveVisitor> VisitReserveVisitors { get; set; } = new List<VisitReserveVisitor>();
}
