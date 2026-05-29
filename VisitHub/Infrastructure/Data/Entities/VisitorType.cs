using System;
using System.Collections.Generic;

namespace VisitHub.Infrastructure.Data.Entities;

public partial class VisitorType
{
    public int VisitorTypeId { get; set; }

    public string VisitorTypeName { get; set; } = null!;

    public bool IsActive { get; set; }

    public virtual ICollection<Visitor> Visitors { get; set; } = new List<Visitor>();
}
