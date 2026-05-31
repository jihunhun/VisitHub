using Microsoft.AspNetCore.Components;

namespace VisitHub.Components.Shared;

/// <summary>
/// EmailVerificationBox code-behind.
/// Mock 단계에서는 고정 코드 "123456"으로 인증을 시뮬레이션한다.
/// </summary>
public partial class EmailVerificationBox
{
    /// <summary>인증 목적 코드 (SIGNUP / FIND_ID / PASSWORD_RESET / GUEST_ACCESS)</summary>
    [Parameter]
    public string PurposeCode { get; set; } = "SIGNUP";

    /// <summary>외부에서 이메일 초기값을 주입할 수 있음</summary>
    [Parameter]
    public string? InitialEmail { get; set; }

    /// <summary>인증 완료 시 호출. 인증된 이메일 주소를 전달.</summary>
    [Parameter, EditorRequired]
    public EventCallback<string> OnVerified { get; set; }

    // ─── 내부 상태 ────────────────────────────────────────────────────────────
    private string Email { get; set; } = string.Empty;
    private string InputCode { get; set; } = string.Empty;
    private bool IsSending { get; set; }
    private bool CodeSent { get; set; }
    private bool IsVerified { get; set; }
    private string? ErrorMessage { get; set; }

    // Mock: 고정 인증 코드
    private const string MockVerifyCode = "123456";

    protected override void OnParametersSet()
    {
        // 외부에서 이메일 초기값이 주입된 경우 설정
        if (!string.IsNullOrEmpty(InitialEmail) && string.IsNullOrEmpty(Email))
            Email = InitialEmail;
    }

    /// <summary>인증 코드 발송 (Mock: 실제 발송 없이 콘솔 출력)</summary>
    private async Task SendCodeAsync()
    {
        if (string.IsNullOrWhiteSpace(Email)) return;

        IsSending = true;
        ErrorMessage = null;

        // Mock: 500ms 지연으로 네트워크 요청 시뮬레이션
        await Task.Delay(500);

        Console.WriteLine($"[Mock EmailVerification] PurposeCode={PurposeCode}, Email={Email}, Code={MockVerifyCode}");

        CodeSent = true;
        IsSending = false;
        InputCode = string.Empty;
    }

    /// <summary>인증 코드 확인</summary>
    private async Task VerifyCodeAsync()
    {
        ErrorMessage = null;

        if (InputCode != MockVerifyCode)
        {
            ErrorMessage = "인증 코드가 올바르지 않습니다. 다시 확인해주세요.";
            return;
        }

        IsVerified = true;

        // 인증 완료 콜백으로 이메일 전달
        await OnVerified.InvokeAsync(Email);
    }
}
