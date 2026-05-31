using Microsoft.AspNetCore.Components;

namespace VisitHub.Components.Shared;

/// <summary>Pagination 컴포넌트 code-behind</summary>
public partial class Pagination
{
    /// <summary>전체 데이터 건수</summary>
    [Parameter, EditorRequired]
    public int TotalCount { get; set; }

    /// <summary>페이지당 표시 건수 (기본 8건)</summary>
    [Parameter]
    public int PageSize { get; set; } = 8;

    /// <summary>현재 페이지 번호 (1-based)</summary>
    [Parameter]
    public int CurrentPage { get; set; } = 1;

    /// <summary>페이지 변경 시 호출되는 콜백. 선택된 페이지 번호를 전달한다.</summary>
    [Parameter, EditorRequired]
    public EventCallback<int> OnPageChanged { get; set; }

    /// <summary>전체 페이지 수</summary>
    private int TotalPages => (int)Math.Ceiling((double)TotalCount / PageSize);

    /// <summary>현재 페이지의 첫 번째 아이템 번호</summary>
    private int StartItem => (CurrentPage - 1) * PageSize + 1;

    /// <summary>현재 페이지의 마지막 아이템 번호</summary>
    private int EndItem => Math.Min(CurrentPage * PageSize, TotalCount);

    /// <summary>
    /// 표시할 페이지 번호 목록 (최대 5개).
    /// 현재 페이지 기준으로 좌우 2페이지씩 표시.
    /// </summary>
    private IEnumerable<int> PageNumbers
    {
        get
        {
            int start = Math.Max(1, CurrentPage - 2);
            int end = Math.Min(TotalPages, start + 4);
            // 끝에서 범위를 조정 (끝 페이지 근처에서 5개 유지)
            start = Math.Max(1, end - 4);
            return Enumerable.Range(start, end - start + 1);
        }
    }

    private async Task GoPage(int page) =>
        await OnPageChanged.InvokeAsync(page);

    private async Task GoPrev()
    {
        if (CurrentPage > 1)
            await OnPageChanged.InvokeAsync(CurrentPage - 1);
    }

    private async Task GoNext()
    {
        if (CurrentPage < TotalPages)
            await OnPageChanged.InvokeAsync(CurrentPage + 1);
    }
}
