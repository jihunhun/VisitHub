using System;
using System.Collections.Generic;

namespace VisitHub.Infrastructure.Data.Entities;

public partial class EmailOutbox
{
    public int EmailOutboxId { get; set; }

    public string ToEmail { get; set; } = null!;

    public string TemplateCode { get; set; } = null!;

    public string Subject { get; set; } = null!;

    public string? ResendMessageId { get; set; }

    public string StatusCode { get; set; } = null!;

    public string? PayloadJson { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? SentAt { get; set; }

    public string? ErrorMessage { get; set; }

    public int RetryCount { get; set; }
}
