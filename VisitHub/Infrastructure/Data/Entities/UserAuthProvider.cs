using System;
using System.Collections.Generic;

namespace VisitHub.Infrastructure.Data.Entities;

public partial class UserAuthProvider
{
    public int UserAuthProviderId { get; set; }

    public int UserId { get; set; }

    public string ProviderCode { get; set; } = null!;

    public string ProviderSubject { get; set; } = null!;

    public string? ProviderEmail { get; set; }

    public DateTime LinkedAt { get; set; }

    public virtual User User { get; set; } = null!;
}
