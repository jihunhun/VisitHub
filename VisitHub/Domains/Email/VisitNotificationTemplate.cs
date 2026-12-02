using System.Net;
using System.Text.Json;
using VisitHub.Infrastructure.Data.Entities;

namespace VisitHub.Domains.Email;

/// <summary>
/// 방문신청 알림 메일 템플릿.
/// 큐 적재(VisitService)와 발송(EmailService)이 같은 클래스를 사용해 제목/본문 형식을 한 곳에서 관리한다.
/// </summary>
public static class VisitNotificationTemplate
{
    public const string ApprovalRequest = "VISIT_APPROVAL_REQUEST"; // 결재 요청 (결재자)
    public const string Approved = "VISIT_APPROVED";                // 최종 승인 (신청자)
    public const string Rejected = "VISIT_REJECTED";                // 반려 (신청자)

    /// <summary>
    /// 발송 대기(QUEUED) 상태의 아웃박스 행 생성.
    /// 호출한 쪽에서 상태 변경과 함께 한 번에 저장해야 한다.
    /// </summary>
    public static EmailOutbox CreateOutbox(string templateCode, string toEmail, VisitNotificationPayload payload)
    {
        return new EmailOutbox
        {
            ToEmail = toEmail,
            TemplateCode = templateCode,
            Subject = GetSubject(templateCode, payload),
            StatusCode = "QUEUED",
            RetryCount = 0,
            PayloadJson = JsonSerializer.Serialize(payload),
            CreatedAt = DateTime.UtcNow,
        };
    }

    /// <summary>템플릿 코드 여부 확인 (발송 시 알림 메일만 처리하기 위해 사용)</summary>
    public static bool IsVisitTemplate(string templateCode)
        => templateCode is ApprovalRequest or Approved or Rejected;

    /// <summary>메일 제목</summary>
    public static string GetSubject(string templateCode, VisitNotificationPayload payload) => templateCode switch
    {
        ApprovalRequest => $"[VisitHub] 방문 신청 결재 요청 (#{payload.VisitReserveId})",
        Approved => $"[VisitHub] 방문 신청이 승인되었습니다 (#{payload.VisitReserveId})",
        Rejected => $"[VisitHub] 방문 신청이 반려되었습니다 (#{payload.VisitReserveId})",
        _ => "[VisitHub] 방문 신청 알림"
    };

    /// <summary>
    /// 메일 본문(HTML) 생성.
    /// 사용자 입력값은 모두 HTML 인코딩한다. baseUrl이 비어 있으면 링크를 넣지 않는다.
    /// </summary>
    public static string RenderHtml(string templateCode, VisitNotificationPayload payload, string? baseUrl)
    {
        var intro = templateCode switch
        {
            ApprovalRequest => "결재가 필요한 방문 신청이 있습니다.",
            Approved => "방문 신청이 최종 승인되었습니다.",
            Rejected => "방문 신청이 반려되었습니다.",
            _ => "방문 신청 알림입니다."
        };

        var linkText = templateCode == ApprovalRequest ? "결재함으로 이동" : "신청 내역 확인";

        var rows = new List<(string Label, string Value)>
        {
            ("신청번호", $"#{payload.VisitReserveId}"),
            ("신청자", payload.ApplicantName ?? "-"),
            ("방문 목적", payload.Purpose ?? "-"),
            ("방문 장소", payload.VisitLocation ?? "-"),
            ("방문 기간", $"{payload.StartVisitDate:yyyy/MM/dd HH:mm} ~ {payload.EndVisitDate:yyyy/MM/dd HH:mm}"),
        };

        if (templateCode == Rejected)
            rows.Add(("반려 사유", payload.RejectReason ?? "-"));

        var tableRows = string.Join("", rows.Select(r =>
            $"<tr><td style=\"padding:4px 12px 4px 0;color:#64748b\">{r.Label}</td>" +
            $"<td style=\"padding:4px 0\">{WebUtility.HtmlEncode(r.Value)}</td></tr>"));

        var link = string.IsNullOrWhiteSpace(baseUrl) || string.IsNullOrEmpty(payload.LinkPath)
            ? string.Empty
            : $"<p><a href=\"{WebUtility.HtmlEncode(baseUrl.TrimEnd('/') + payload.LinkPath)}\">{linkText}</a></p>";

        return $"<p>{intro}</p><table>{tableRows}</table>{link}";
    }
}

/// <summary>알림 메일 본문 데이터 (EmailOutbox.PayloadJson에 저장)</summary>
public class VisitNotificationPayload
{
    public int VisitReserveId { get; set; }
    public string? ApplicantName { get; set; }
    public string? Purpose { get; set; }
    public string? VisitLocation { get; set; }
    public DateTime StartVisitDate { get; set; }
    public DateTime EndVisitDate { get; set; }
    public string? RejectReason { get; set; }

    /// <summary>메일 속 링크 경로 (사이트 주소는 발송 시 App:BaseUrl 설정으로 붙임)</summary>
    public string? LinkPath { get; set; }
}
