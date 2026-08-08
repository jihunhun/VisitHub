using System;
using System.Collections.Generic;

namespace VisitHub.Infrastructure.Data.Entities;

public partial class VisitReserveVisitor
{
    public int VisitReserveVisitorId { get; set; }

    public int VisitReserveId { get; set; }

    public int VisitorId { get; set; }

    public int VisitorTypeId { get; set; }

    public bool IsPrimary { get; set; }

    public int SortOrder { get; set; }

    public virtual VisitReserve VisitReserve { get; set; } = null!;

    public virtual Visitor Visitor { get; set; } = null!;

    public virtual VisitorType VisitorType { get; set; } = null!;
}
