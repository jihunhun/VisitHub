using System.ComponentModel.DataAnnotations;
using VisitHub.Infrastructure.Helpers;

namespace VisitHub.Models;

public class AdminCreateUserModel
{
    [Required(ErrorMessage = "아이디는 필수입니다.")]
    [MinLength(4, ErrorMessage = "아이디는 4자 이상이어야 합니다.")]
    public string LoginId { get; set; } = "";

    public string? Password { get; set; }

    [Required(ErrorMessage = "이름은 필수입니다.")]
    public string Name { get; set; } = "";

    public string? Email { get; set; }

    [RegularExpression(PhoneNumber.Pattern, ErrorMessage = PhoneNumber.InvalidMessage)]

    public string? Mobile { get; set; }

    public DateOnly? BirthDate { get; set; }

    public string GradeCode { get; set; } = "USER";
}

public class BulkUserRow
{
    public int RowNumber { get; set; }
    public AdminCreateUserModel Data { get; set; } = new();
    public bool IsSelected { get; set; } = true;
    public bool IsValid { get; set; }
    public string? ErrorMessage { get; set; }
}
