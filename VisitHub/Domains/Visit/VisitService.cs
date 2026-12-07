using Microsoft.EntityFrameworkCore;
using VisitHub.Domains.Email;
using VisitHub.Infrastructure.Helpers;
using VisitHub.Infrastructure.Data.Entities;
using VisitHub.Infrastructure.Data.UnitOfWork;
using VisitHub.Models;

namespace VisitHub.Domains.Visit;

public class VisitService : IVisitService
{
    private readonly IUnitOfWork _db;
    private readonly ILogger<VisitService> _logger;

    public VisitService(IUnitOfWork db, ILogger<VisitService> logger)
    {
        _db = db;
        _logger = logger;
    }
    
    /// <summary>
    /// 모든 방문신청 조회
    /// </summary>
    /// <param name="statusFilter"></param>
    /// <param name="keyword"></param>
    /// <returns></returns>
    public async Task<List<VisitReserveDto>> GetAllVisitsAsync(string? statusFilter = null, string? keyword = null)
    {
        var query = _db.VisitReserve.Query()
            .Include(v => v.ApplicantUser)
            .AsQueryable();

        // 상태 필터
        if (!string.IsNullOrEmpty(statusFilter) && statusFilter != "ALL")
            query = query.Where(v => v.StatusCode == statusFilter);

        // 키워드 검색: 신청자명, 방문목적, 방문장소, 이메일 대상
        if (!string.IsNullOrEmpty(keyword))
        {
            query = query.Where(v =>
                (v.ApplicantUser != null && v.ApplicantUser.Name.Contains(keyword)) ||
                (v.GuestName != null && v.GuestName.Contains(keyword)) ||
                (v.Purpose != null && v.Purpose.Contains(keyword)) ||
                (v.VisitLocation != null && v.VisitLocation.Contains(keyword)) ||
                (v.GuestEmail != null && v.GuestEmail.Contains(keyword)));
        }

        var result = query.OrderByDescending(v => v.InsertDate).ToList();
        return result.Select(ToVisitRserveDto).ToList();
    }
    
    /// <summary>
    /// 방문 유형 조회
    /// </summary>
    /// <returns></returns>
    public async Task<List<VisitorTypeDto>> GetVisitorTypesAsync()
    {
        var visitorTypes = await _db.VisitorTypes.Query().ToListAsync();
        
        return visitorTypes.Select(ToVisitorTypeDto).ToList();
    }
    
    /// <summary>
    /// 방문신청 정보 조회
    /// </summary>
    /// <param name="visitReserveId"></param>
    /// <returns></returns>
    public async Task<VisitReserveDto?> GetVisitDetailAsync(int visitReserveId)
    {
        // 1. 방문예약 조회
        var visitReserve = await _db.VisitReserve.Query()
            .Include(v => v.ApplicantUser)
            .FirstOrDefaultAsync(r => r.VisitReserveId == visitReserveId);
        
        if (visitReserve == null) return null;
        
        // 2. 방문 예약이 존재하면 DTO로 변환
        var vrDto = ToVisitRserveDto(visitReserve);
        
        // 3. 해당 방문예약에 대한 방문자/동행자 조회
        var vrv = await _db.VisitReserveVisitors.Query()
            .Where(v => v.VisitReserveId == visitReserveId)
            .Include(v => v.Visitor)
            .Include(v => v.VisitorType)
            .ToListAsync();

        // 4. DTO에 방문자/예약자 추가
        vrDto.Visitors = vrv.Select(v => new VisitorDto
        {
            VisitorId =  v.VisitorId,
            Name = v.Visitor.Name,
            Email = v.Visitor.Email,
            Mobile = v.Visitor.Mobile,
            VisitorTypeId =  v.VisitorTypeId,
            VisitorTypeName = v.VisitorType?.VisitorTypeName ?? "일반방문",
            IsPrimary = v.IsPrimary
        }).ToList();

        // 5. 결재 현황 조회 (단계 순)
        var approvals = await _db.VisitApprovals.Query()
            .Where(a => a.VisitReserveId == visitReserveId)
            .Include(a => a.ApproverUser)
            .OrderBy(a => a.StepOrder)
            .ToListAsync();

        vrDto.Approvals = approvals.Select(a => new ApprovalStepDto
        {
            VisitApprovalId = a.VisitApprovalId,
            VisitReserveId = a.VisitReserveId,
            StepOrder = a.StepOrder,
            ApproverUserId = a.ApproverUserId,
            ApproverName = a.ApproverUser?.Name ?? "-",
            DecisionCode = a.DecisionCode,
            Comment = a.Comment,
            DecidedAt = KoreanTime.FromUtc(a.DecidedAt)   // UTC 저장 → 한국 시간 표시
        }).ToList();

        return vrDto;
    }
    
    /// <summary>
    /// 내 방문신청 조회
    /// </summary>
    /// <param name="userId"></param>
    /// <returns></returns>
    public async Task<List<VisitReserveDto>> GetMyVisitsAsync(int userId)
    {
        var result = await _db.VisitReserve.Query()
            .Where(v => v.ApplicantUserId == userId)
            .OrderByDescending(v => v.InsertDate)
            .ToListAsync();

        return result.Select(ToVisitRserveDto).ToList();
    }

    /// <summary>
    /// 비회원 방문신청 조회
    /// </summary>
    /// <param name="guestEmail"></param>
    /// <returns></returns>
    public async Task<List<VisitReserveDto>> GetGuestVisitsAsync(string guestEmail)
    {
        var result = await _db.VisitReserve.Query()
            .Where(v => v.ApplicantUserId == null && v.GuestEmail == guestEmail)
            .OrderByDescending(v => v.InsertDate)
            .ToListAsync();

        return result.Select(ToVisitRserveDto).ToList();
    }
    
    public async Task<ApiResponse<int>> CreateVisitAsync(VisitApplyModel model, int? applicantUserId, string statusCode)
    {
        try
        {
            // 0. 결재라인 존재 여부에 따라 Status 결정
            var approvalLines = await _db.ApprovalLines.Query()
                .Where(a => a.IsActive)
                .OrderBy(a => a.StepOrder)
                .ToListAsync();

            // DRAFT 저장 요청이면 그대로 DRAFT, 나머지(PENDING 요청)는 결재라인 유무에 따라 결정
            var finalStatus = statusCode == "DRAFT" ? "DRAFT" : (approvalLines.Any() ? "PENDING" : "APPROVED");

            // 입력값 검증·정리 (제출 시 방문 일시 검증, 연락처 형식 통일)
            var prepared = PrepareVisitInput(model, statusCode);
            if (!prepared.IsSuccess) return ApiResponse<int>.Fail(prepared);

            // 1. Visitor 생성
            var visitorEntities = new List<Visitor>();

            foreach (var (v, i) in model.Visitors.Select((v, i) => (v, i)))
            {
                Visitor? visitor = null;

                if (applicantUserId != null && i == 0)
                {
                    // 회원 대표 방문자: 신청 시점의 정보를 보존하기 위해 매번 새로 저장
                    // (Visitor.UserId로 연결해 재사용하면 내 정보 수정 시 과거 신청 기록까지 바뀜)
                    visitor = new Visitor
                    {
                        Name = v.Name,
                        Email = v.Email,
                        Mobile = v.Mobile,
                        BirthDate = v.BirthDate,
                        InsertDate = DateTime.UtcNow,
                    };
                    await _db.Visitors.AddAsync(visitor);
                }
                else
                {
                    var existing = await _db.Visitors.Query()
                        .Where(vi => vi.Email == v.Email && vi.Name == v.Name)
                        .FirstOrDefaultAsync();
                    
                    if (existing != null)
                    {
                        visitor = existing; // 재사용
                    }
                    else
                    {
                        visitor = new Visitor
                        {
                            Name = v.Name,
                            Email = v.Email,
                            Mobile = v.Mobile,
                            BirthDate = v.BirthDate,
                            InsertDate = DateTime.UtcNow,
                        };
                        await _db.Visitors.AddAsync(visitor); // 신규일 때만
                    }
                }
                
                visitorEntities.Add(visitor);
            }
            
            // 2. VisitReserve 생성
            var visitReserve = new VisitReserve()
            {
                ApplicantUserId = applicantUserId,
                Purpose = model.Purpose,
                VisitLocation = model.VisitLocation,
                StartVisitDate = model.StartVisitDate,
                EndVisitDate = model.EndVisitDate,
                StatusCode = finalStatus,
                GuestName = applicantUserId == null ? model.Visitors[0].Name : null,
                GuestEmail = applicantUserId == null ? model.Visitors[0].Email : null,
                GuestMobile = applicantUserId == null ? model.Visitors[0].Mobile : null,
                CurrentApprovalStep = finalStatus == "PENDING" ? 1 : 0,
                RequiredApprovalCount = approvalLines.Count,
                InsertDate = DateTime.UtcNow,
            };

            await _db.VisitReserve.AddAsync(visitReserve); // context에 추가만

            // 3. VisitReserveVisitor 생성
            foreach (var (v, i) in visitorEntities.Select((v, i) => (v, i)))
            {
                var vrv = new VisitReserveVisitor()
                {
                    VisitReserve = visitReserve,
                    Visitor = v,
                    VisitorTypeId = model.Visitors[i].VisitorTypeId,
                    IsPrimary = i == 0,
                    SortOrder = i + 1,
                };

                await _db.VisitReserveVisitors.AddAsync(vrv); // context에 추가만
            };

            // 4. VisitApproval 생성
            if (finalStatus == "PENDING")
            {
                foreach (var line in approvalLines)
                {
                    var vApproval = new VisitApproval()
                    {
                        VisitReserve = visitReserve,
                        StepOrder = line.StepOrder,
                        ApproverUserId = line.UserId,
                        DecisionCode = "PENDING",
                    };

                    await _db.VisitApprovals.AddAsync(vApproval); // context에 추가만
                }
            }

            // 5. 트랜잭션 일괄 처리
            // 알림 메일에 신청번호가 필요하므로 신청 저장 후 같은 트랜잭션에서 알림을 적재한다.
            await using var transaction = await _db.BeginTransactionAsync();
            await _db.SaveChangesAsync();

            // 6. 알림 메일 큐 적재 (결재 요청 또는 바로 승인된 경우 승인 안내)
            await EnqueueSubmitNotificationAsync(visitReserve, finalStatus, approvalLines);
            await _db.SaveChangesAsync();
            await transaction.CommitAsync();

            return ApiResponse<int>.Success(visitReserve.VisitReserveId);
        }
        catch (Exception ex)
        {
            return ServiceFailure.FromException<int>(_logger, ex, "방문 신청");
        }
    }

    public async Task<ApiResponse> UpdateVisitAsync(int visitReserveId, VisitApplyModel model, string statusCode)
    {
        try
        {
            // 0. 방문신청 조회
            var vr = await _db.VisitReserve.FindAsync(visitReserveId);
            var applicantUserId = vr?.ApplicantUserId ?? null;

            // 방문신청 기록이 없거나 DRAFT가 아닌 경우
            if (vr is null)
            {
                return ApiResponse.Fail(ErrorCodes.NotFound, "방문 신청 정보가 존재하지 않습니다.");
            }

            if (vr.StatusCode != "DRAFT")
            {
                return ApiResponse.Fail(ErrorCodes.InvalidState, "임시저장 상태의 신청만 수정할 수 있습니다.");
            }
            
            // 1. 결재라인 존재 여부에 따라 Status 결정
            var approvalLines = await _db.ApprovalLines.Query()
                .Where(a => a.IsActive)
                .OrderBy(a => a.StepOrder)
                .ToListAsync();

            // DRAFT 저장 요청이면 그대로 DRAFT, 나머지(PENDING 요청)는 결재라인 유무에 따라 결정
            var finalStatus = statusCode == "DRAFT" ? "DRAFT" : (approvalLines.Any() ? "PENDING" : "APPROVED");

            // 입력값 검증·정리 (제출 시 방문 일시 검증, 연락처 형식 통일)
            var prepared = PrepareVisitInput(model, statusCode);
            if (!prepared.IsSuccess) return prepared;

            // 2. VisitReserve 업데이트
            vr.Purpose = model.Purpose;
            vr.VisitLocation = model.VisitLocation;
            vr.StartVisitDate = model.StartVisitDate;
            vr.EndVisitDate = model.EndVisitDate;
            vr.StatusCode = finalStatus;
            vr.CurrentApprovalStep = finalStatus == "PENDING" ? 1 : 0;
            vr.RequiredApprovalCount = approvalLines.Count;
            vr.UpdateDate = DateTime.UtcNow;
            
            
            _db.VisitReserve.Update(vr); // context에 추가만

            // 3. VisitReserveVisitor 삭제
            var existingVrvs = await _db.VisitReserveVisitors.Query()
                .Where(v => v.VisitReserveId == visitReserveId)
                .ToListAsync();

            foreach (var vrv in existingVrvs)
                _db.VisitReserveVisitors.Delete(vrv);

            // 4. Visitor 생성
            var visitorEntities = new List<Visitor>();

            foreach (var (v, i) in model.Visitors.Select((v, i) => (v, i)))
            {
                Visitor? visitor = null;

                if (applicantUserId != null && i == 0)
                {
                    // 회원 대표 방문자: 신청 시점의 정보를 보존하기 위해 매번 새로 저장
                    // (Visitor.UserId로 연결해 재사용하면 내 정보 수정 시 과거 신청 기록까지 바뀜)
                    visitor = new Visitor
                    {
                        Name = v.Name,
                        Email = v.Email,
                        Mobile = v.Mobile,
                        BirthDate = v.BirthDate,
                        InsertDate = DateTime.UtcNow,
                    };
                    await _db.Visitors.AddAsync(visitor);
                }
                else
                {
                    var existing = await _db.Visitors.Query()
                        .Where(vi => vi.Email == v.Email && vi.Name == v.Name)
                        .FirstOrDefaultAsync();
                    
                    if (existing != null)
                    {
                        visitor = existing; // 재사용
                    }
                    else
                    {
                        visitor = new Visitor
                        {
                            Name = v.Name,
                            Email = v.Email,
                            Mobile = v.Mobile,
                            BirthDate = v.BirthDate,
                            InsertDate = DateTime.UtcNow,
                        };
                        await _db.Visitors.AddAsync(visitor); // 신규일 때만
                    }
                }
                
                visitorEntities.Add(visitor);
            }
            
            // 5. VisitReserveVisitor 재생성
            foreach (var (v, i) in visitorEntities.Select((v, i) => (v, i)))
            {
                var vrv = new VisitReserveVisitor()
                {
                    VisitReserve = vr,
                    Visitor = v,
                    VisitorTypeId = model.Visitors[i].VisitorTypeId,
                    IsPrimary = i == 0,
                    SortOrder = i + 1,
                };

                await _db.VisitReserveVisitors.AddAsync(vrv); // context에 추가만
            };
            
            // 6. VisitApproval 생성
            if (finalStatus == "PENDING")
            {
                foreach (var line in approvalLines)
                {
                    var vApproval = new VisitApproval()
                    {
                        VisitReserve = vr,
                        StepOrder = line.StepOrder,
                        ApproverUserId = line.UserId,
                        DecisionCode = "PENDING",
                    };

                    await _db.VisitApprovals.AddAsync(vApproval); // context에 추가만
                }
            }

            // 7. 알림 메일 큐 적재 (결재 요청 또는 바로 승인된 경우 승인 안내)
            await EnqueueSubmitNotificationAsync(vr, finalStatus, approvalLines);

            // 8. 트랜잭션 일괄 처리
            await _db.SaveChangesAsync();
            return ApiResponse.Success();
        }
        catch (Exception ex)
        {
            return ServiceFailure.FromException(_logger, ex, "방문 신청 정보 변경");
        }
    }
    
    /// <summary>
    /// 방문신청 취소
    /// </summary>
    /// <param name="visitReserveId"></param>
    /// <returns></returns>
    public async Task<ApiResponse> CancelVisitAsync(int visitReserveId)
    {
        try
        {
            var visit = await _db.VisitReserve.Query()
                .FirstOrDefaultAsync(v => v.VisitReserveId == visitReserveId);

            if (visit == null)
                return ApiResponse.Fail(ErrorCodes.NotFound, "취소할 수 없는 신청입니다.");

            if (visit.StatusCode is not ("DRAFT" or "PENDING"))
                return ApiResponse.Fail(ErrorCodes.InvalidState, "취소할 수 없는 신청입니다.");

            // 결재 대기 행(PENDING)은 그대로 둔다. 결재함은 신청 상태가 PENDING인 건만 조회하므로 영향 없음.
            visit.StatusCode = "CANCELLED";
            visit.UpdateDate = DateTime.UtcNow;
            _db.VisitReserve.Update(visit);

            await _db.SaveChangesAsync();
            return ApiResponse.Success();
        }
        catch (Exception ex)
        {
            return ServiceFailure.FromException(_logger, ex, "방문 신청 취소");
        }
    }

    /// <summary>
    /// 방문신청 삭제 (반려된 신청만 가능)
    /// DB 외래키에 연쇄 삭제가 없으므로 하위 데이터를 먼저 정리한 뒤 신청을 삭제한다.
    /// 방문자(Visitor) 행은 방문 기록이므로 삭제하지 않는다.
    /// </summary>
    /// <param name="visitReserveId"></param>
    /// <returns></returns>
    public async Task<ApiResponse> DeleteVisitAsync(int visitReserveId)
    {
        try
        {
            var visit = await _db.VisitReserve.FindAsync(visitReserveId);

            if (visit == null)
                return ApiResponse.Fail(ErrorCodes.NotFound, "방문 신청 정보가 존재하지 않습니다.");

            if (visit.StatusCode != "REJECTED")
                return ApiResponse.Fail(ErrorCodes.InvalidState, "반려된 신청만 삭제할 수 있습니다.");

            // 1. 결재 행 삭제
            var approvals = await _db.VisitApprovals.Query()
                .Where(a => a.VisitReserveId == visitReserveId)
                .ToListAsync();
            foreach (var approval in approvals)
                _db.VisitApprovals.Delete(approval);

            // 2. 방문자 연결 행 삭제
            var reserveVisitors = await _db.VisitReserveVisitors.Query()
                .Where(v => v.VisitReserveId == visitReserveId)
                .ToListAsync();
            foreach (var reserveVisitor in reserveVisitors)
                _db.VisitReserveVisitors.Delete(reserveVisitor);

            // 3. 이메일 인증 기록의 신청 연결 해제
            var verifications = await _db.Emails.Query()
                .Where(e => e.VisitReserveId == visitReserveId)
                .ToListAsync();
            foreach (var verification in verifications)
            {
                verification.VisitReserveId = null;
                _db.Emails.Update(verification);
            }

            // 4. 신청 삭제
            _db.VisitReserve.Delete(visit);

            await _db.SaveChangesAsync();
            return ApiResponse.Success();
        }
        catch (Exception ex)
        {
            return ServiceFailure.FromException(_logger, ex, "방문 신청 삭제");
        }
    }
    
    /// <summary>
    /// 해당 유저의 방문신청 결재건 조회
    /// </summary>
    /// <param name="approverUserId"></param>
    /// <returns></returns>
    public async Task<List<VisitReserveDto>> GetPendingApprovalsAsync(int approverUserId)
    {
        var result = await _db.VisitApprovals.Query()
            .Where(a => a.ApproverUserId == approverUserId
                        && a.DecisionCode == "PENDING"
                        && a.StepOrder == a.VisitReserve.CurrentApprovalStep
                        && a.VisitReserve.StatusCode == "PENDING")
            .Include(v => v.VisitReserve)
            .ThenInclude(r => r.ApplicantUser)
            .OrderByDescending(a => a.VisitReserve.InsertDate)
            .ToListAsync();
        
        return result.Select(a => ToVisitRserveDto(a.VisitReserve)).ToList();
    }
    
    /// <summary>
    /// 방문신청 승인
    /// </summary>
    /// <param name="visitReserveId"></param>
    /// <param name="approverUserId"></param>
    /// <param name="comment"></param>
    /// <returns></returns>
    public async Task<ApiResponse> ApproveVisitAsync(int visitReserveId, int approverUserId, string? comment = null)
    {
        try
        {
            var visit = await _db.VisitReserve.Query()
                .Include(v => v.VisitApprovals)
                .FirstOrDefaultAsync(v => v.VisitReserveId == visitReserveId);

            // 결재 진행 중인 신청만 처리
            if (visit is null) return ApiResponse.Fail(ErrorCodes.NotFound, NotApprovableMessage);
            if (visit.StatusCode != "PENDING") return ApiResponse.Fail(ErrorCodes.InvalidState, NotApprovableMessage);

            // 현재 단계의 결재 항목 (해당 신청 + 해당 결재자 + 미처리 건만)
            var approval = visit.VisitApprovals
                .FirstOrDefault(a => a.ApproverUserId == approverUserId
                                     && a.StepOrder == visit.CurrentApprovalStep
                                     && a.DecisionCode == "PENDING");

            if (approval == null) return ApiResponse.Fail(ErrorCodes.InvalidState, NotApprovableMessage);

            approval.DecisionCode = "APPROVED";
            approval.DecidedAt = DateTime.UtcNow;
            approval.Comment = comment;
            _db.VisitApprovals.Update(approval);

            // 다음 단계 여부 확인
            var nextStep = visit.CurrentApprovalStep + 1;
            var nextApproval = visit.VisitApprovals.FirstOrDefault(a => a.StepOrder == nextStep);

            if (nextApproval != null)
            {
                visit.CurrentApprovalStep = nextStep;
                // StatusCode는 PENDING 유지

                // 다음 단계 결재자에게 결재 요청 알림
                await EnqueueApprovalRequestAsync(visit, nextApproval.ApproverUserId);
            }
            else
            {
                // 모든 결재 완료
                visit.StatusCode = "APPROVED";
                visit.ApprovedAt = DateTime.UtcNow;

                // 신청자에게 승인 알림
                await EnqueueResultAsync(visit, VisitNotificationTemplate.Approved);
            }

            _db.VisitReserve.Update(visit);
            await _db.SaveChangesAsync();

            return ApiResponse.Success();
        }
        catch (Exception ex)
        {
            return ServiceFailure.FromException(_logger, ex, "승인 처리");
        }
    }
    
    /// <summary>
    /// 방문신청 결재 반려
    /// </summary>
    /// <param name="visitReserveId"></param>
    /// <param name="approverUserId"></param>
    /// <param name="rejectReason"></param>
    /// <returns></returns>
    public async Task<ApiResponse> RejectVisitAsync(int visitReserveId, int approverUserId, string rejectReason)
    {
        try
        {
            var visit = await _db.VisitReserve.Query()
                .Include(v => v.VisitApprovals)
                .FirstOrDefaultAsync(v => v.VisitReserveId == visitReserveId);

            // 결재 진행 중인 신청만 처리
            if (visit is null) return ApiResponse.Fail(ErrorCodes.NotFound, NotApprovableMessage);
            if (visit.StatusCode != "PENDING") return ApiResponse.Fail(ErrorCodes.InvalidState, NotApprovableMessage);

            // 현재 단계의 결재 항목 (해당 신청 + 해당 결재자 + 미처리 건만)
            var approval = visit.VisitApprovals
                .FirstOrDefault(a => a.ApproverUserId == approverUserId
                                     && a.StepOrder == visit.CurrentApprovalStep
                                     && a.DecisionCode == "PENDING");

            if (approval == null) return ApiResponse.Fail(ErrorCodes.InvalidState, NotApprovableMessage);

            approval.DecisionCode = "REJECTED";
            approval.DecidedAt = DateTime.UtcNow;
            approval.Comment = rejectReason;
            _db.VisitApprovals.Update(approval);

            visit.StatusCode = "REJECTED";
            visit.RejectedAt = DateTime.UtcNow;
            visit.RejectReason = rejectReason;
            visit.RejectedByUserId = approverUserId;
            _db.VisitReserve.Update(visit);

            // 신청자에게 반려 알림 (사유 포함)
            await EnqueueResultAsync(visit, VisitNotificationTemplate.Rejected);

            await _db.SaveChangesAsync();
            return ApiResponse.Success();
        }
        catch (Exception ex)
        {
            return ServiceFailure.FromException(_logger, ex, "반려 처리");
        }
    }

    /// <summary>
    /// 신청 저장 전 입력값 검증·정리
    /// - 제출(DRAFT 외): 방문 일시 검증, 연락처를 000-0000-0000 형식으로 통일 (잘못된 번호는 입력값 오류)
    /// - 임시저장(DRAFT): 검증하지 않고, 형식을 맞출 수 있는 연락처만 정리
    /// </summary>
    private static ApiResponse PrepareVisitInput(VisitApplyModel model, string statusCode)
    {
        var isDraft = statusCode == "DRAFT";

        if (!isDraft && VisitApplyModel.ValidateVisitPeriod(model.StartVisitDate, model.EndVisitDate) is { } error)
            return ApiResponse.Fail(ErrorCodes.InvalidInput, error.Message);

        foreach (var visitor in model.Visitors)
        {
            if (isDraft)
            {
                visitor.Mobile = PhoneNumber.ForDisplay(visitor.Mobile);
                continue;
            }

            var mobile = PhoneNumber.TryNormalize(visitor.Mobile);
            if (!mobile.IsSuccess) return mobile;

            visitor.Mobile = mobile.Data ?? string.Empty;
        }

        return ApiResponse.Success();
    }

    /// <summary>결재할 수 없는 상태(없음, 결재 진행 중 아님, 현재 단계 결재자 아님) 공통 메시지</summary>
    private const string NotApprovableMessage = "처리할 수 없는 결재입니다.";

    #region 알림 메일 큐 적재
    // 알림은 EmailOutbox에 QUEUED로만 추가하고, 호출한 메서드가 상태 변경과 함께 한 번에 저장한다.
    // 실제 발송은 EmailOutboxWorker(백그라운드)가 처리한다.

    /// <summary>
    /// 신청 제출 시 알림: 결재 진행(PENDING)이면 1단계 결재자에게 결재 요청,
    /// 결재라인이 없어 바로 승인(APPROVED)되면 신청자에게 승인 안내 (임시저장은 알림 없음)
    /// </summary>
    private async Task EnqueueSubmitNotificationAsync(VisitReserve visit, string finalStatus, List<ApprovalLine> approvalLines)
    {
        if (finalStatus == "PENDING" && approvalLines.Count > 0)
            await EnqueueApprovalRequestAsync(visit, approvalLines[0].UserId);
        else if (finalStatus == "APPROVED")
            await EnqueueResultAsync(visit, VisitNotificationTemplate.Approved);
    }

    /// <summary>결재 요청 알림 (결재자 이메일이 없으면 적재하지 않음)</summary>
    private async Task EnqueueApprovalRequestAsync(VisitReserve visit, int approverUserId)
    {
        var approver = await _db.Users.FindAsync(approverUserId);
        if (string.IsNullOrWhiteSpace(approver?.Email)) return;

        var payload = await CreatePayloadAsync(visit, "/admin/approvals");
        await _db.EmailOutboxes.AddAsync(
            VisitNotificationTemplate.CreateOutbox(VisitNotificationTemplate.ApprovalRequest, approver.Email, payload));
    }

    /// <summary>결과(승인/반려) 알림: 회원은 회원 이메일, 비회원은 신청 시 인증한 이메일로 발송</summary>
    private async Task EnqueueResultAsync(VisitReserve visit, string templateCode)
    {
        string? toEmail;
        string linkPath;

        if (visit.ApplicantUserId != null)
        {
            var applicant = await _db.Users.FindAsync(visit.ApplicantUserId.Value);
            toEmail = applicant?.Email;
            linkPath = $"/visits/{visit.VisitReserveId}";
        }
        else
        {
            toEmail = visit.GuestEmail;
            linkPath = "/visit/guest/lookup";
        }

        if (string.IsNullOrWhiteSpace(toEmail)) return;

        var payload = await CreatePayloadAsync(visit, linkPath);
        await _db.EmailOutboxes.AddAsync(VisitNotificationTemplate.CreateOutbox(templateCode, toEmail, payload));
    }

    /// <summary>알림 메일 본문 데이터 생성</summary>
    private async Task<VisitNotificationPayload> CreatePayloadAsync(VisitReserve visit, string linkPath)
    {
        var applicantName = visit.GuestName;
        if (visit.ApplicantUserId != null)
            applicantName = (await _db.Users.FindAsync(visit.ApplicantUserId.Value))?.Name;

        return new VisitNotificationPayload
        {
            VisitReserveId = visit.VisitReserveId,
            ApplicantName = applicantName,
            Purpose = visit.Purpose,
            VisitLocation = visit.VisitLocation,
            StartVisitDate = visit.StartVisitDate,
            EndVisitDate = visit.EndVisitDate,
            RejectReason = visit.RejectReason,
            LinkPath = linkPath,
        };
    }

    #endregion

    /// <summary>
    /// Entity => Dto 변환 메서드
    /// </summary>
    private static VisitorTypeDto ToVisitorTypeDto(VisitorType v) => new()
    {
        VisitorTypeId =  v.VisitorTypeId,
        TypeName = v.VisitorTypeName,
    };

    private static VisitReserveDto ToVisitRserveDto(VisitReserve v) => new()
    {
        VisitReserveId =  v.VisitReserveId,
        ApplicantUserId =  v.ApplicantUserId,
        ApplicantName = v.ApplicantUser?.Name ?? null,
        Purpose = v.Purpose,
        VisitLocation =  v.VisitLocation,
        StartVisitDate =  v.StartVisitDate,
        EndVisitDate =   v.EndVisitDate,
        StatusCode =  v.StatusCode,
        CurrentApprovalStep = v.CurrentApprovalStep,
        RequiredApprovalCount =  v.RequiredApprovalCount,
        ApprovedAt = KoreanTime.FromUtc(v.ApprovedAt),   // UTC 저장 → 한국 시간 표시
        RejectedAt  =  KoreanTime.FromUtc(v.RejectedAt),
        RejectReason =  v.RejectReason,
        CompletedAt =   KoreanTime.FromUtc(v.CompletedAt),
        GuestName =  v.GuestName,
        GuestEmail = v.GuestEmail,
        GuestMobile =  v.GuestMobile,
        InsertDate =  KoreanTime.FromUtc(v.InsertDate),
    };

    private static VisitorDto ToVisitorDto(Visitor v) => new()
    {
        VisitorId = v.VisitorId,
        Name =  v.Name,
        Email = v.Email,
        Mobile = v.Mobile,
    };
}
