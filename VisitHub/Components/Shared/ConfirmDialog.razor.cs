using Microsoft.AspNetCore.Components;

namespace VisitHub.Components.Shared;

/// <summary>ConfirmDialog 컴포넌트 code-behind</summary>
public partial class ConfirmDialog
{
    /// <summary>모달 표시 여부</summary>
    [Parameter]
    public bool IsVisible { get; set; }

    /// <summary>모달 제목</summary>
    [Parameter]
    public string Title { get; set; } = "확인";

    /// <summary>본문 메시지</summary>
    [Parameter]
    public string Message { get; set; } = string.Empty;

    /// <summary>추가 안내 메시지 (선택, 작은 회색 텍스트로 표시)</summary>
    [Parameter]
    public string? SubMessage { get; set; }

    /// <summary>위험 동작 여부 (true: 빨간 아이콘 + danger 버튼)</summary>
    [Parameter]
    public bool IsDestructive { get; set; }

    /// <summary>거절 사유 입력 필드 표시 여부</summary>
    [Parameter]
    public bool IsReasonRequired { get; set; }

    /// <summary>확인 버튼 텍스트 (기본: "확인")</summary>
    [Parameter]
    public string ConfirmText { get; set; } = "확인";

    /// <summary>취소 버튼 텍스트 (기본: "취소")</summary>
    [Parameter]
    public string CancelText { get; set; } = "취소";

    /// <summary>확인 클릭 시 호출. IsReasonRequired=true인 경우 사유 문자열을 전달.</summary>
    [Parameter]
    public EventCallback<string?> OnConfirm { get; set; }

    /// <summary>취소 클릭 시 호출</summary>
    [Parameter]
    public EventCallback OnCancel { get; set; }

    /// <summary>거절 사유 입력값</summary>
    private string InputReason { get; set; } = string.Empty;

    /// <summary>거절 사유 미입력 에러 표시 여부</summary>
    private bool ShowReasonError { get; set; }

    private async Task HandleConfirm()
    {
        // 사유 입력이 필요한데 비어있으면 에러 표시
        if (IsReasonRequired && string.IsNullOrWhiteSpace(InputReason))
        {
            ShowReasonError = true;
            return;
        }

        ShowReasonError = false;
        await OnConfirm.InvokeAsync(IsReasonRequired ? InputReason : null);
        InputReason = string.Empty;
    }

    private async Task HandleCancel()
    {
        ShowReasonError = false;
        InputReason = string.Empty;
        await OnCancel.InvokeAsync();
    }
}
