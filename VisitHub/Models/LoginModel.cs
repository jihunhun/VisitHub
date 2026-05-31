using System.ComponentModel.DataAnnotations;

namespace VisitHub.Models;

/// <summary>로그인 폼 바인딩 모델</summary>
public class LoginModel
{
    [Required(ErrorMessage = "아이디를 입력해주세요.")]
    public string LoginId { get; set; } = string.Empty;

    [Required(ErrorMessage = "비밀번호를 입력해주세요.")]
    public string Password { get; set; } = string.Empty;
}
