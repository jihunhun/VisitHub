using System.ComponentModel.DataAnnotations;
using VisitHub.Infrastructure.Helpers;

namespace VisitHub.Models;

/// <summary>회원가입 폼 바인딩 모델</summary>
public class SignupModel
{
    [Required(ErrorMessage = "아이디를 입력해주세요.")]
    [MinLength(4, ErrorMessage = "아이디는 4자 이상이어야 합니다.")]
    public string LoginId { get; set; } = string.Empty;

    [Required(ErrorMessage = "비밀번호를 입력해주세요.")]
    [MinLength(6, ErrorMessage = "비밀번호는 6자 이상이어야 합니다.")]
    public string Password { get; set; } = string.Empty;

    [Required(ErrorMessage = "비밀번호 확인을 입력해주세요.")]
    [Compare(nameof(Password), ErrorMessage = "비밀번호가 일치하지 않습니다.")]
    public string PasswordConfirm { get; set; } = string.Empty;

    [Required(ErrorMessage = "이름을 입력해주세요.")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "이메일을 입력해주세요.")]
    [EmailAddress(ErrorMessage = "올바른 이메일 형식이 아닙니다.")]
    public string Email { get; set; } = string.Empty;

    [RegularExpression(PhoneNumber.Pattern, ErrorMessage = PhoneNumber.InvalidMessage)]

    public string? Mobile { get; set; }

    public DateOnly? BirthDate { get; set; }

    /// <summary>이메일 인증 완료 여부 (EmailVerificationBox에서 설정)</summary>
    public bool EmailVerified { get; set; }
}
