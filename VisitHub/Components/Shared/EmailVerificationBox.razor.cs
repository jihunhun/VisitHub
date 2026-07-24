using Microsoft.AspNetCore.Components;
using VisitHub.Domains.Email;

namespace VisitHub.Components.Shared;

/// <summary>
/// EmailVerificationBox code-behind.
/// </summary>
public partial class EmailVerificationBox
{
    /// <summary>이메일 서비스 의존성</summary>
    [Inject] private IEmailService EmailService { get; set; } = default!;
    
    /// <summary>이메일 발송 전 외부에서 주입하는 검증 콜백(null 반환 시 통과, 실패 시 오류 문자열 반환)</summary>
    [Parameter]
    public Func<string, Task<string?>>? ValidateEmail { get; set; }

    /// <summary>인증 목적 코드 (SIGNUP / FIND_ID / PASSWORD_RESET / GUEST_ACCESS)</summary>
    [Parameter]
    public EmailPurposeCode PurposeCode { get; set; } = EmailPurposeCode.Signup;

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

    protected override void OnParametersSet()
    {
        // 외부에서 이메일 초기값이 주입된 경우 설정
        if (!string.IsNullOrEmpty(InitialEmail) && string.IsNullOrEmpty(Email))
            Email = InitialEmail;
    }

    /// <summary>인증 코드 발송</summary>
    private async Task SendCodeAsync()
    {
        if (string.IsNullOrWhiteSpace(Email)) return;

        IsSending = true;
        ErrorMessage = null;

        // 외부 검증 콜백이 있으면 발송 전에 실행
        if (ValidateEmail is not null)
        {
            var validationError = await ValidateEmail(Email);
            if (validationError is not null)
            {
                ErrorMessage = validationError;
                IsSending = false;
                return;
            }
        }
        
        try
        {
            await EmailService.SendCodeAsync(Email, PurposeCode);
            CodeSent = true;
        }
        catch (InvalidOperationException ex)
        {
            ErrorMessage = ex.Message;
        }
        catch (Exception)
        {
            ErrorMessage = "인증번호 전송 중 오류가 발생했습니다.";
        }
        finally
        {
            IsSending = false;
            InputCode = string.Empty;
        }
    }

    /// <summary>인증 코드 확인</summary>
    private async Task VerifyCodeAsync()
    {
        ErrorMessage = null;
        
        try
        {
            var isSuccess = await EmailService.VerifycationCodeAsync(Email, InputCode, PurposeCode);
            
            if (!isSuccess)
            {
                ErrorMessage = "인증 코드가 올바르지 않습니다. 다시 확인해주세요.";
                return;
            }
            
            IsVerified = true;

            // 인증 완료 콜백으로 이메일 전달
            await OnVerified.InvokeAsync(Email);
        }
        catch (InvalidOperationException ex)
        {
            ErrorMessage = ex.Message;
        }
        catch (Exception)
        {
            ErrorMessage = "인증번호 확인 중 오류가 발생했습니다.";
        }
    }
}
