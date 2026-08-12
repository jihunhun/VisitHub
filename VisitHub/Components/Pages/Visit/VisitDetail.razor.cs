using Microsoft.AspNetCore.Components;
using VisitHub.Domains.Visit;
using VisitHub.Models;
using VisitHub.Services.Mock;

namespace VisitHub.Components.Pages.Visit;

/// <summary>방문 신청 상세 페이지 code-behind</summary>
public partial class VisitDetail
{
    [Inject] private IVisitService VisitService { get; set; } = default!;
    [Inject] private NavigationManager Navigation { get; set; } = default!;

    /// <summary>URL 경로 파라미터 (/visits/{VisitReserveId})</summary>
    [Parameter]
    public int VisitReserveId { get; set; }

    private VisitReserveDto? Visit { get; set; }

    protected override async Task OnInitializedAsync()
    {
        Visit = await VisitService.GetVisitDetailAsync(VisitReserveId);
    }

    /// <summary>브라우저 뒤로가기 (JS interop)</summary>
    private void GoBack()
    {
        Navigation.NavigateTo("/my/visits");
    }
}
