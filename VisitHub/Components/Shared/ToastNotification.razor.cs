using Microsoft.AspNetCore.Components;

namespace VisitHub.Components.Shared;

/// <summary>토스트 알림 유형</summary>
public enum ToastType { Success, Error, Info }

/// <summary>
/// ToastNotification code-behind.
/// 사용법: 페이지에 ref를 선언하고 ShowAsync() 메서드를 호출한다.
/// 
/// 예시:
///   @code { private ToastNotification _toast = default!; }
///   await _toast.ShowAsync("저장되었습니다.", ToastType.Success);
/// </summary>
public partial class ToastNotification
{
    /// <summary>표시 여부</summary>
    private bool IsVisible { get; set; }

    /// <summary>메시지 내용</summary>
    private string Message { get; set; } = string.Empty;

    /// <summary>알림 유형</summary>
    private ToastType Type { get; set; } = ToastType.Info;

    /// <summary>유형에 따른 배경 CSS 클래스</summary>
    private string ToastClass => Type switch
    {
        ToastType.Success => "bg-emerald-600",
        ToastType.Error   => "bg-red-600",
        _                 => "bg-slate-700"
    };

    private CancellationTokenSource? _cts;

    /// <summary>토스트 알림을 표시한다. durationMs 이후 자동으로 사라진다.</summary>
    public async Task ShowAsync(string message, ToastType type = ToastType.Info, int durationMs = 3000)
    {
        // 이전 타이머 취소
        _cts?.Cancel();
        _cts = new CancellationTokenSource();

        Message = message;
        Type = type;
        IsVisible = true;
        StateHasChanged();

        try
        {
            await Task.Delay(durationMs, _cts.Token);
            IsVisible = false;
            StateHasChanged();
        }
        catch (TaskCanceledException)
        {
            // 새 알림이 표시되어 취소된 경우 - 정상
        }
    }

    private void Hide()
    {
        _cts?.Cancel();
        IsVisible = false;
    }
}
