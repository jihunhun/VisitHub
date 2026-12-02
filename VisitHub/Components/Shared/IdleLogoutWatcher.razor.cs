using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace VisitHub.Components.Shared;

/// <summary>
/// IdleLogoutWatcher code-behind.
/// 30분 동안 입력이 없으면 자동 로그아웃하고, 2분 전부터 안내 창을 표시한다.
/// (마지막 활동 시각은 탭 간에 공유되어 한 탭에서 사용 중이면 다른 탭도 로그아웃되지 않음)
/// </summary>
public partial class IdleLogoutWatcher : IAsyncDisposable
{
    /// <summary>무활동 허용 시간 (분)</summary>
    private const int TimeoutMinutes = 30;

    /// <summary>로그아웃 전 안내 창 표시 시간 (분)</summary>
    private const int WarningMinutes = 2;

    [Inject] private IJSRuntime JS { get; set; } = default!;

    private DotNetObjectReference<IdleLogoutWatcher>? _selfRef;

    /// <summary>로그아웃까지 남은 시간 (초). null이면 안내 창 숨김</summary>
    private int? RemainingSeconds { get; set; }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!firstRender) return;

        _selfRef = DotNetObjectReference.Create(this);
        await JS.InvokeVoidAsync("visitHubIdle.start", _selfRef,
            TimeSpan.FromMinutes(TimeoutMinutes).TotalMilliseconds,
            TimeSpan.FromMinutes(WarningMinutes).TotalMilliseconds);
    }

    /// <summary>경고 구간 진입 (JS에서 1초마다 남은 시간 전달)</summary>
    [JSInvokable]
    public void OnWarning(int remainingSeconds)
    {
        RemainingSeconds = remainingSeconds;
        StateHasChanged();
    }

    /// <summary>다른 탭의 활동으로 경고 구간을 벗어난 경우</summary>
    [JSInvokable]
    public void OnActive()
    {
        RemainingSeconds = null;
        StateHasChanged();
    }

    private async Task KeepAliveAsync()
    {
        RemainingSeconds = null;
        await JS.InvokeVoidAsync("visitHubIdle.keepAlive");
    }

    private async Task LogoutNowAsync()
    {
        await JS.InvokeVoidAsync("visitHubIdle.logoutNow");
    }

    /// <summary>남은 시간 표시 (예: 1분 30초)</summary>
    private static string FormatRemaining(int seconds)
        => seconds >= 60 ? $"{seconds / 60}분 {seconds % 60}초" : $"{seconds}초";

    public async ValueTask DisposeAsync()
    {
        // 서버 사전 렌더링(prerender) 중에는 OnAfterRenderAsync가 실행되지 않아 감시가 시작되지 않음
        // → JS 호출 자체가 불가능하므로 시작된 경우에만 중지
        if (_selfRef is null) return;

        try
        {
            await JS.InvokeVoidAsync("visitHubIdle.stop");
        }
        catch (JSDisconnectedException)
        {
            // 회로가 이미 끊긴 경우 (페이지 이동/종료) 무시
        }

        _selfRef.Dispose();
    }
}
