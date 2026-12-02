using Microsoft.AspNetCore.Components;
using VisitHub.Models;

namespace VisitHub.Components.Shared;

/// <summary>
/// VisitDetailView code-behind.
/// 접근 권한 확인은 이 컴포넌트를 사용하는 페이지에서 처리한다.
/// </summary>
public partial class VisitDetailView
{
    /// <summary>표시할 방문 신청 (방문자/결재 현황 포함)</summary>
    [Parameter, EditorRequired]
    public VisitReserveDto Visit { get; set; } = default!;
}
