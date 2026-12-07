using Microsoft.AspNetCore.Components;
using VisitHub.Auth;
using VisitHub.Components.Shared;
using VisitHub.Domains.Visit;
using VisitHub.Models;

namespace VisitHub.Components.Pages.Visit;

/// <summary>
/// 비회원용 방문 신청 상세 페이지 code-behind.
/// 이메일 인증(GuestAccessState)을 마친 비회원 본인 신청만 조회·취소할 수 있다.
/// </summary>
public partial class GuestVisitDetail
{
    [Inject] private IVisitService VisitService { get; set; } = default!;
    [Inject] private GuestAccessState GuestAccess { get; set; } = default!;

    /// <summary>URL 경로 파라미터 (/visit/guest/visits/{VisitReserveId})</summary>
    [Parameter]
    public int VisitReserveId { get; set; }

    private VisitReserveDto? Visit { get; set; }
    private string? ErrorMessage { get; set; }
    private bool ShowCancelDialog { get; set; }
    private ToastNotification _toast = default!;

    /// <summary>인증이 유효하고 결재 진행 중(PENDING)인 신청만 취소 버튼 표시</summary>
    private bool CanCancel =>
        Visit is { StatusCode: "PENDING", ApplicantUserId: null }
        && GuestAccess.CanAccess(Visit.GuestEmail);

    protected override async Task OnInitializedAsync()
    {
        var visit = await VisitService.GetVisitDetailAsync(VisitReserveId);

        // 존재하지 않는 신청과 권한 없는 신청을 구분하지 않음 (다른 사람 신청 존재 여부 노출 방지)
        if (visit == null || visit.ApplicantUserId != null || !GuestAccess.CanAccess(visit.GuestEmail))
        {
            ErrorMessage = "비회원 신청 조회에서 이메일 인증 후 확인할 수 있습니다.";
            return;
        }

        Visit = visit;
    }

    /// <summary>신청 취소 확인 처리 (인증 만료 등은 다시 확인)</summary>
    private async Task ConfirmCancelAsync(string? _)
    {
        ShowCancelDialog = false;

        if (!CanCancel)
        {
            await _toast.ShowAsync("취소할 수 없는 신청입니다. 인증이 만료되었다면 다시 인증해주세요.", ToastType.Error);
            return;
        }

        try
        {
            var result = await VisitService.CancelVisitAsync(VisitReserveId);
            Visit = await VisitService.GetVisitDetailAsync(VisitReserveId);

            if (result.IsSuccess)
                await _toast.ShowAsync("신청이 취소되었습니다.", ToastType.Success);
            else
                await _toast.ShowAsync(result.Message, ToastType.Error);
        }
        catch (Exception)
        {
            await _toast.ShowAsync("처리 중 오류가 발생했습니다. 잠시 후 다시 시도해주세요.", ToastType.Error);
        }
    }
}
