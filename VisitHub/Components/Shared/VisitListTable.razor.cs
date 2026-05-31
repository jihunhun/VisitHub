using Microsoft.AspNetCore.Components;
using VisitHub.Models;

namespace VisitHub.Components.Shared;

/// <summary>VisitListTable 컴포넌트 code-behind</summary>
public partial class VisitListTable
{
    /// <summary>표시할 방문 신청 목록</summary>
    [Parameter, EditorRequired]
    public List<VisitReserveDto> Items { get; set; } = new();

    /// <summary>true: 승인/거절 버튼 표시 (결재 대기함 모드)</summary>
    [Parameter]
    public bool ShowApprovalActions { get; set; }

    /// <summary>true: REJECTED 항목에 삭제 버튼 표시 (SYSTEM_ADMIN 전용)</summary>
    [Parameter]
    public bool ShowDeleteAction { get; set; }

    /// <summary>승인 버튼 클릭 시 호출. VisitReserveId를 전달.</summary>
    [Parameter]
    public EventCallback<int> OnApprove { get; set; }

    /// <summary>거절 버튼 클릭 시 호출. VisitReserveId를 전달.</summary>
    [Parameter]
    public EventCallback<int> OnReject { get; set; }

    /// <summary>삭제 버튼 클릭 시 호출. VisitReserveId를 전달.</summary>
    [Parameter]
    public EventCallback<int> OnDelete { get; set; }
}
