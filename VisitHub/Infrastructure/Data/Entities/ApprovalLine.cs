using System;
using System.Collections.Generic;

namespace VisitHub.Infrastructure.Data.Entities;

public partial class ApprovalLine
{
    public int ApprovalLineId { get; set; }

    public int StepOrder { get; set; }

    public int UserId { get; set; }

    public bool IsActive { get; set; }

    public DateTime InsertDate { get; set; }

    public virtual User User { get; set; } = null!;
}
