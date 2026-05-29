using System;
using System.Collections.Generic;

namespace VisitHub.Infrastructure.Data.Entities;

public partial class Visitor
{
    public int VisitorId { get; set; }

    public int? UserId { get; set; }

    public int VisitorTypeId { get; set; }

    public string Name { get; set; } = null!;

    public DateOnly? BirthDate { get; set; }

    public string? Mobile { get; set; }

    public string? Email { get; set; }

    public DateTime InsertDate { get; set; }

    public DateTime? UpdateDate { get; set; }

    public string? UpdateIp { get; set; }

    public virtual User? User { get; set; }

    public virtual ICollection<VisitReserveVisitor> VisitReserveVisitors { get; set; } = new List<VisitReserveVisitor>();

    public virtual VisitorType VisitorType { get; set; } = null!;
}
