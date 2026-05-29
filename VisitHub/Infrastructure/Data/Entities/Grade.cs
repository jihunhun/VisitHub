using System;
using System.Collections.Generic;

namespace VisitHub.Infrastructure.Data.Entities;

public partial class Grade
{
    public int GradeId { get; set; }

    public string GradeCode { get; set; } = null!;

    public string GradeName { get; set; } = null!;

    public int SortOrder { get; set; }

    public virtual ICollection<User> Users { get; set; } = new List<User>();
}
