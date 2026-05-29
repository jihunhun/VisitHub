using System;
using System.Collections.Generic;

namespace VisitHub.Infrastructure.Data.Entities;

public partial class EmailVerification
{
    public int EmailVerificationId { get; set; }

    public int? UserId { get; set; }

    public string Email { get; set; } = null!;

    public string PurposeCode { get; set; } = null!;

    public string TokenHash { get; set; } = null!;

    public DateTime ExpiresAt { get; set; }

    public DateTime? UsedAt { get; set; }

    public int? VisitReserveId { get; set; }

    public virtual User? User { get; set; }

    public virtual VisitReserve? VisitReserve { get; set; }
}
