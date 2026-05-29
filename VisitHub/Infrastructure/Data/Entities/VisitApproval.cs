using System;
using System.Collections.Generic;

namespace VisitHub.Infrastructure.Data.Entities;

public partial class VisitApproval
{
    public int VisitApprovalId { get; set; }

    public int VisitReserveId { get; set; }

    public int StepOrder { get; set; }

    public int ApproverUserId { get; set; }

    public string DecisionCode { get; set; } = null!;

    public string? Comment { get; set; }

    public DateTime? DecidedAt { get; set; }

    public virtual User ApproverUser { get; set; } = null!;

    public virtual VisitReserve VisitReserve { get; set; } = null!;
}
