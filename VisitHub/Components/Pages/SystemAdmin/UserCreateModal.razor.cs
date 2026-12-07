using ClosedXML.Excel;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using VisitHub.Domains.Users;
using VisitHub.Infrastructure.Helpers;
using VisitHub.Models;

namespace VisitHub.Components.Pages.SystemAdmin;

public partial class UserCreateModal
{
    [Inject] private IUserService UserService { get; set; } = default!;

    [Parameter] public bool IsVisible { get; set; }
    [Parameter] public EventCallback OnCancel { get; set; }
    [Parameter] public EventCallback OnCreated { get; set; }

    private enum Tab { Single, Bulk }
    private Tab ActiveTab { get; set; } = Tab.Single;

    #region 단일 생성

    private AdminCreateUserModel SingleModel { get; set; } = new();
    private string? LoginIdCheckMessage { get; set; }
    private bool LoginIdAvailable { get; set; }
    private string? SingleErrorMessage { get; set; }
    private bool IsSingleLoading { get; set; }

    private void OnLoginIdInput(ChangeEventArgs e)
    {
        LoginIdCheckMessage = null;
        LoginIdAvailable = false;
    }

    private async Task CheckLoginIdDuplicate()
    {
        if (string.IsNullOrWhiteSpace(SingleModel.LoginId))
        {
            LoginIdCheckMessage = "아이디를 먼저 입력해주세요.";
            LoginIdAvailable = false;
            return;
        }

        var isDuplicate = await UserService.IsLoginIdDuplicateAsync(SingleModel.LoginId);
        LoginIdAvailable = !isDuplicate;
        LoginIdCheckMessage = isDuplicate ? "이미 사용 중인 아이디입니다." : "사용 가능한 아이디입니다.";
    }

    private async Task HandleSingleSubmit()
    {
        if (!LoginIdAvailable)
        {
            SingleErrorMessage = "아이디 중복 확인을 먼저 진행해주세요.";
            return;
        }

        IsSingleLoading = true;
        SingleErrorMessage = null;

        try
        {
            var result = await UserService.AdminCreateUserAsync(SingleModel);
            if (!result.IsSuccess)
            {
                SingleErrorMessage = result.Message;
                return;
            }

            await OnCreated.InvokeAsync();
            ResetSingleForm();
        }
        catch (Exception)
        {
            SingleErrorMessage = "유저 생성 중 오류가 발생했습니다.";
        }
        finally
        {
            IsSingleLoading = false;
        }
    }

    private void ResetSingleForm()
    {
        SingleModel = new AdminCreateUserModel();
        LoginIdCheckMessage = null;
        LoginIdAvailable = false;
        SingleErrorMessage = null;
    }

    #endregion

    #region 일괄 생성

    private List<BulkUserRow> BulkRows { get; set; } = new();
    private string? BulkParseError { get; set; }
    private string? BulkResultMessage { get; set; }
    private bool BulkResultIsError { get; set; }
    private bool IsBulkLoading { get; set; }

    private async Task HandleFileUpload(InputFileChangeEventArgs e)
    {
        BulkParseError = null;
        BulkRows.Clear();

        var file = e.File;
        var ext = Path.GetExtension(file.Name).ToLowerInvariant();

        try
        {
            using var stream = file.OpenReadStream(maxAllowedSize: 5 * 1024 * 1024);

            List<string[]> rows;

            if (ext == ".xlsx")
            {
                rows = ParseExcel(stream);
            }
            else if (ext is ".csv" or ".txt")
            {
                rows = await ParseCsvAsync(stream);
            }
            else
            {
                BulkParseError = ".csv, .txt, .xlsx 파일만 업로드 가능합니다.";
                return;
            }

            if (rows.Count == 0)
            {
                BulkParseError = "파일에 데이터가 없습니다.";
                return;
            }

            BulkRows = await BuildBulkRowsAsync(rows);
        }
        catch (Exception ex)
        {
            BulkParseError = $"파일 파싱 중 오류가 발생했습니다: {ex.Message}";
        }
    }

    private static List<string[]> ParseExcel(Stream stream)
    {
        var rows = new List<string[]>();

        using var workbook = new XLWorkbook(stream);
        var sheet = workbook.Worksheets.First();

        bool isFirst = true;
        foreach (var row in sheet.RowsUsed())
        {
            var cells = row.CellsUsed().Select(c => c.GetString().Trim()).ToArray();
            if (cells.Length == 0) continue;

            // 첫 행이 헤더인지 확인 (첫 셀이 숫자가 아니면 헤더로 간주)
            if (isFirst && !int.TryParse(cells[0], out _) && !IsLikeLoginId(cells[0]))
            {
                isFirst = false;
                continue;
            }
            isFirst = false;

            rows.Add(cells);
        }

        return rows;
    }

    private static async Task<List<string[]>> ParseCsvAsync(Stream stream)
    {
        var rows = new List<string[]>();
        using var reader = new StreamReader(stream);

        bool isFirst = true;
        string? line;
        while ((line = await reader.ReadLineAsync()) != null)
        {
            if (string.IsNullOrWhiteSpace(line)) continue;

            var cells = line.Split(',').Select(c => c.Trim()).ToArray();

            // 첫 행이 헤더인지 확인
            if (isFirst && cells.Length > 0 && !IsLikeLoginId(cells[0]))
            {
                isFirst = false;
                continue;
            }
            isFirst = false;

            rows.Add(cells);
        }

        return rows;
    }

    private async Task<List<BulkUserRow>> BuildBulkRowsAsync(List<string[]> rawRows)
    {
        // 아이디 목록을 한 번에 가져와 중복 확인 (개별 DB 조회 최소화)
        var loginIds = rawRows
            .Where(r => r.Length > 0)
            .Select(r => r[0])
            .Where(id => !string.IsNullOrWhiteSpace(id))
            .Distinct()
            .ToList();

        var duplicateIds = new HashSet<string>();
        foreach (var id in loginIds)
        {
            if (await UserService.IsLoginIdDuplicateAsync(id))
                duplicateIds.Add(id);
        }

        var result = new List<BulkUserRow>();
        for (int i = 0; i < rawRows.Count; i++)
        {
            var cells = rawRows[i];
            var row = new BulkUserRow { RowNumber = i + 1 };

            var loginId = GetCell(cells, 0);
            var password = GetCell(cells, 1);
            var name = GetCell(cells, 2);
            var email = GetCell(cells, 3);
            var mobile = GetCell(cells, 4);
            var birthDateStr = GetCell(cells, 5);
            var gradeCode = GetCell(cells, 6);

            row.Data = new AdminCreateUserModel
            {
                LoginId = loginId ?? "",
                Password = password,
                Name = name ?? "",
                Email = email,
                // 하이픈 없는 번호(01012345678)도 000-0000-0000 형식으로 맞춰서 미리보기에 표시
                Mobile = string.IsNullOrWhiteSpace(mobile) ? null : PhoneNumber.ForDisplay(mobile),
                GradeCode = NormalizeGradeCode(gradeCode)
            };

            // 생년월일 파싱
            if (!string.IsNullOrEmpty(birthDateStr))
                row.Data.BirthDate = ParseDate(birthDateStr);

            // 유효성 검사
            if (string.IsNullOrWhiteSpace(loginId))
            {
                row.IsValid = false;
                row.ErrorMessage = "아이디가 없습니다.";
            }
            else if (loginId.Length < 4)
            {
                row.IsValid = false;
                row.ErrorMessage = "아이디는 4자 이상이어야 합니다.";
            }
            else if (duplicateIds.Contains(loginId))
            {
                row.IsValid = false;
                row.ErrorMessage = "이미 존재하는 아이디입니다.";
            }
            else if (string.IsNullOrWhiteSpace(name))
            {
                row.IsValid = false;
                row.ErrorMessage = "이름이 없습니다.";
            }
            else if (!string.IsNullOrEmpty(birthDateStr) && row.Data.BirthDate == null)
            {
                row.IsValid = false;
                row.ErrorMessage = "생년월일 형식이 올바르지 않습니다. (YYYY-MM-DD)";
            }
            else if (!string.IsNullOrWhiteSpace(mobile) && PhoneNumber.TryFormat(mobile) == null)
            {
                row.IsValid = false;
                row.ErrorMessage = "연락처 형식이 올바르지 않습니다. (숫자 10~11자리)";
            }
            else
            {
                row.IsValid = true;
                row.IsSelected = true;
            }

            if (!row.IsValid)
                row.IsSelected = false;

            result.Add(row);
        }

        return result;
    }

    private async Task HandleBulkSubmit()
    {
        var targets = BulkRows.Where(r => r.IsValid && r.IsSelected).Select(r => r.Data).ToList();
        if (targets.Count == 0) return;

        IsBulkLoading = true;
        BulkResultMessage = null;

        try
        {
            var (success, fail) = await UserService.AdminBulkCreateUsersAsync(targets);
            BulkResultIsError = fail > 0;
            BulkResultMessage = fail == 0
                ? $"{success}명이 성공적으로 생성되었습니다."
                : $"{success}명 생성 완료, {fail}명 실패.";

            if (success > 0)
                await OnCreated.InvokeAsync();
        }
        catch (Exception)
        {
            BulkResultIsError = true;
            BulkResultMessage = "일괄 생성 중 오류가 발생했습니다.";
        }
        finally
        {
            IsBulkLoading = false;
        }
    }

    private void ToggleAllValid(ChangeEventArgs e)
    {
        var value = (bool)(e.Value ?? false);
        foreach (var row in BulkRows.Where(r => r.IsValid))
            row.IsSelected = value;
    }

    private void ClearBulkFile()
    {
        BulkRows.Clear();
        BulkParseError = null;
        BulkResultMessage = null;
    }

    #endregion

    #region 공통 핸들러

    private async Task HandleCancel()
    {
        ResetAll();
        await OnCancel.InvokeAsync();
    }

    private void ResetAll()
    {
        ActiveTab = Tab.Single;
        ResetSingleForm();
        ClearBulkFile();
    }

    #endregion

    #region 헬퍼

    private static string? GetCell(string[] cells, int index)
    {
        if (index >= cells.Length) return null;
        var val = cells[index].Trim();
        return string.IsNullOrEmpty(val) ? null : val;
    }

    private static DateOnly? ParseDate(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        return DateOnly.TryParseExact(value, "yyyy-MM-dd", out var date) ? date : null;
    }

    private static string NormalizeGradeCode(string? raw) => raw?.ToUpperInvariant() switch
    {
        "ADMIN" => "ADMIN",
        "SYSTEM_ADMIN" => "SYSTEM_ADMIN",
        _ => "USER"
    };

    private static string GetGradeLabel(string gradeCode) => gradeCode switch
    {
        "SYSTEM_ADMIN" => "최고 관리자",
        "ADMIN" => "관리자",
        _ => "일반 유저"
    };

    // 첫 셀이 로그인 ID처럼 생겼는지 판단 (헤더 자동 감지용)
    private static bool IsLikeLoginId(string value) =>
        value.Length >= 2 && value.All(c => char.IsLetterOrDigit(c) || c == '_');

    #endregion
}
