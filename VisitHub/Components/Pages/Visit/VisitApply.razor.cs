using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using System.Security.Claims;
using VisitHub.Auth;
using VisitHub.Components.Shared;
using VisitHub.Domains.Users;
using VisitHub.Domains.Visit;
using VisitHub.Infrastructure.Helpers;
using VisitHub.Models;

namespace VisitHub.Components.Pages.Visit;

/// <summary>
/// 방문 신청 페이지 code-behind.
/// DRAFT 임시저장과 신청 완료(PENDING/APPROVED) 두 가지 흐름을 처리한다.
/// </summary>
public partial class VisitApply
{
    [Inject] private IVisitService VisitService { get; set; } = default!;
    [Inject] private IUserService UserService { get; set; } = default!;
    [Inject] private AuthenticationStateProvider AuthProvider { get; set; } = default!;
    [Inject] private NavigationManager Navigation { get; set; } = default!;

    /// <summary>DRAFT 이어서 작성 시 기존 신청 ID (쿼리스트링으로 전달)</summary>
    [Parameter]
    [SupplyParameterFromQuery]
    public int? ReserveId { get; set; }

    private VisitApplyModel Model { get; set; } = new();
    private List<VisitorTypeDto> VisitorTypes { get; set; } = new();
    private bool IsLoading { get; set; }
    private bool IsLoggedIn { get; set; }
    
    private ToastNotification _toast = default!;

    protected override async Task OnInitializedAsync()
    {
        // 유저정보 자동 입력
        var userId =  await GetCurrentUserIdAsync();
        IsLoggedIn = userId.HasValue;
        
        if (userId.HasValue)
        {
            var user = await UserService.GetUserByIdAsync(userId.Value);
            if (user != null)
            {
                Model.Visitors[0].Name = user.Name;
                Model.Visitors[0].Email = user.Email;
                // 하이픈 없이 저장된 기존 번호도 형식을 맞춰서 채움 (수정 불가 칸이라 형식 검증에 걸리지 않도록)
                Model.Visitors[0].Mobile = PhoneNumber.ForDisplay(user.Mobile);
            }
        }
        
        // 방문자 유형 목록 로드
        VisitorTypes = await VisitService.GetVisitorTypesAsync();

        // DRAFT 이어서 작성: 기존 데이터 로드 (본인이 작성한 임시저장 건만 허용)
        if (ReserveId.HasValue)
        {
            var existing = await VisitService.GetVisitDetailAsync(ReserveId.Value);
            if (existing != null && existing.StatusCode == "DRAFT" && existing.ApplicantUserId == userId)
            {
                Model.ReserveId = ReserveId;
                Model.Purpose = existing.Purpose ?? string.Empty;
                Model.VisitLocation = existing.VisitLocation ?? string.Empty;
                Model.StartVisitDate = existing.StartVisitDate;
                Model.EndVisitDate = existing.EndVisitDate;
                Model.Visitors[0].VisitorTypeId = existing.Visitors[0].VisitorTypeId;

                var companions = existing.Visitors
                    .Where(v => !v.IsPrimary)
                    .Select(v => new VisitorInputModel
                    {
                        Name = v.Name,
                        Email = v.Email ?? string.Empty,
                        Mobile = PhoneNumber.ForDisplay(v.Mobile),
                        VisitorTypeId = v.VisitorTypeId
                    });

                foreach (var companion in companions)
                {
                    Model.Visitors.Add(companion);
                }
            }
        }
    }

    /// <summary>방문자 행 추가</summary>
    private void AddVisitor()
    {
        Model.Visitors.Add(new VisitorInputModel());
    }

    /// <summary>방문자 행 삭제 (최소 1명 유지)</summary>
    private void RemoveVisitor(int index)
    {
        if (Model.Visitors.Count > 1 && index > 0)
            Model.Visitors.RemoveAt(index);
    }

    /// <summary>임시저장 버튼 처리</summary>
    private async Task HandleSaveDraftAsync()
    {
        IsLoading = true;
        var userId = await GetCurrentUserIdAsync();

        try
        {
            ApiResponse result;
            if (Model.ReserveId.HasValue)
            {
                result = await VisitService.UpdateVisitAsync(Model.ReserveId.Value, Model, "DRAFT");
            }
            else
            {
                var created = await VisitService.CreateVisitAsync(Model, userId, "DRAFT");
                if (created.IsSuccess) Model.ReserveId = created.Data;
                result = created;
            }

            if (!result.IsSuccess)
            {
                await _toast.ShowAsync(result.Message, ToastType.Error);
                return;
            }

            await _toast.ShowAsync("임시저장 되었습니다.", ToastType.Info);
        }
        catch (Exception)
        {
            await _toast.ShowAsync("임시저장 중 오류가 발생했습니다. 잠시 후 다시 시도해주세요.", ToastType.Error);
        }
        finally
        {
            IsLoading = false;
        }
    }

    /// <summary>신청 완료 폼 제출 처리</summary>
    private async Task HandleSubmitAsync()
    {
        IsLoading = true;
        var userId = await GetCurrentUserIdAsync();

        // "PENDING" 요청: VisitService가 결재라인 유무에 따라 PENDING/APPROVED 결정
        ApiResponse result = Model.ReserveId.HasValue
            ? await VisitService.UpdateVisitAsync(Model.ReserveId.Value, Model, "PENDING")
            : await VisitService.CreateVisitAsync(Model, userId, "PENDING");

        if (!result.IsSuccess)
        {
            // 서버 검증 실패 (방문 일시, 연락처 형식 등) 또는 저장 오류
            IsLoading = false;
            await _toast.ShowAsync(result.Message, ToastType.Error);
            return;
        }

        Navigation.NavigateTo("/my/visits");
    }

    /// <summary>현재 로그인한 사용자 ID 조회</summary>
    private async Task<int?> GetCurrentUserIdAsync()
    {
        var authState = await AuthProvider.GetAuthenticationStateAsync();
        var idClaim = authState.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return int.TryParse(idClaim, out var id) ? id : null;
    }
}
