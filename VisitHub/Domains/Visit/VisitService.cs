using System.Security.Cryptography;
using CryptoManager.Cryptography.Interfaces;
using Microsoft.EntityFrameworkCore;
using VisitHub.Infrastructure.Data.Entities;
using VisitHub.Infrastructure.Data.UnitOfWork;
using VisitHub.Models;

namespace VisitHub.Domains.Visit;

public class VisitService : IVisitService
{
    private readonly IUnitOfWork _db;
    private readonly IHashProvider _hashProvider;
    
    public  VisitService(IUnitOfWork db,  IHashProvider hashProvider)
    {
        _db = db;
        _hashProvider = hashProvider;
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
    
    public async Task<int> CreateVisitAsync(VisitApplyModel model, int? applicantUserId, string statusCode)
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

            // 1. Visitor 생성
            var visitorEntities = new List<Visitor>();

            foreach (var (v, i) in model.Visitors.Select((v, i) => (v, i)))
            {
                Visitor? visitor = null;

                if (applicantUserId != null && i == 0)
                {
                    var existing = await _db.Visitors.Query()
                        .Where(v => v.UserId == applicantUserId)
                        .FirstOrDefaultAsync();
                    if (existing != null)
                    {
                        visitor = existing; // 재사용, AddAsync 호출 안 함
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
                GuestAccessTokenHash = (applicantUserId == null && statusCode == "PENDING") ? _hashProvider.ComputeHash(CreateToken()) : null,
                GuestTokenExpiresAt = (applicantUserId == null && statusCode == "PENDING") ? model.StartVisitDate.Date.AddDays(-1) : null,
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
            await _db.SaveChangesAsync();

            return visitReserve.VisitReserveId;
        }
        catch (DbUpdateException ex)
        {
            throw new InvalidOperationException("방문 신청 처리 중 오류가 발생했습니다.", ex);
        }
        catch (Exception ex) when (ex is not InvalidOperationException)
        {
            throw new InvalidOperationException("방문 신청 중 알 수 없는 오류가 발생했습니다.", ex);
        }
    }

    public async Task UpdateVisitAsync(int visitReserveId, VisitApplyModel model, string statusCode)
    {
        try
        {
            // 0. 방문신청 조회
            var vr = await _db.VisitReserve.FindAsync(visitReserveId);
            var applicantUserId = vr?.ApplicantUserId ?? null;

            // 방문신청 기록이 없거나 DRAFT가 아닌 경우
            if (vr is not { StatusCode: "DRAFT" })
            {
                throw new InvalidOperationException("방문 신청 정보가 존재하지 않습니다.");
            }
            
            // 1. 결재라인 존재 여부에 따라 Status 결정
            var approvalLines = await _db.ApprovalLines.Query()
                .Where(a => a.IsActive)
                .OrderBy(a => a.StepOrder)
                .ToListAsync();

            // DRAFT 저장 요청이면 그대로 DRAFT, 나머지(PENDING 요청)는 결재라인 유무에 따라 결정
            var finalStatus = statusCode == "DRAFT" ? "DRAFT" : (approvalLines.Any() ? "PENDING" : "APPROVED");

            // 2. VisitReserve 업데이트
            vr.Purpose = model.Purpose;
            vr.VisitLocation = model.VisitLocation;
            vr.StartVisitDate = model.StartVisitDate;
            vr.EndVisitDate = model.EndVisitDate;
            vr.StatusCode = finalStatus;
            vr.CurrentApprovalStep = finalStatus == "PENDING" ? 1 : 0;
            vr.RequiredApprovalCount = approvalLines.Count;
            vr.GuestAccessTokenHash = (applicantUserId == null && finalStatus == "PENDING")
                ? _hashProvider.ComputeHash(CreateToken())
                : null;
            vr.GuestTokenExpiresAt = (applicantUserId == null && finalStatus == "PENDING")
                ? model.StartVisitDate.Date.AddDays(-1)
                : null;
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
                    var existing = await _db.Visitors.Query()
                        .Where(v => v.UserId == applicantUserId)
                        .FirstOrDefaultAsync();
                    if (existing != null)
                    {
                        visitor = existing; // 재사용, AddAsync 호출 안 함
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
            
            // 7. 트랜잭션 일괄 처리
            await _db.SaveChangesAsync();
            
        }
        catch (DbUpdateException ex)
        {
            throw new InvalidOperationException("방문 신청 정보 변경 중 오류가 발생했습니다.", ex);
        }
        catch (Exception ex) when (ex is not InvalidOperationException)
        {
            throw new InvalidOperationException("방문 신청 정보 변경 중 알 수 없는 오류가 발생했습니다.", ex);
        }
    }
    
    /// <summary>
    /// 방문신청 취소
    /// </summary>
    /// <param name="visitReserveId"></param>
    /// <returns></returns>
    public async Task<bool> CancelVisitAsync(int visitReserveId)
    {
        var visit = await _db.VisitReserve.Query()
            .FirstOrDefaultAsync(v => v.VisitReserveId == visitReserveId);
        
        if (visit == null || visit.StatusCode is not ("DRAFT" or "PENDING"))
            return false;

        visit.StatusCode = "CANCELLED";
        return true;
    }
    
    public async Task<bool> DeleteVisitAsync(int visitReserveId)
    {
        var visit = await _db.VisitReserve.FindAsync(visitReserveId);
        
        if (visit == null || visit.StatusCode != "REJECTED")
            return false;

        _db.VisitReserve.Delete(visit);
        return true;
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
    public async Task<bool> ApproveVisitAsync(int visitReserveId, int approverUserId, string? comment = null)
    {
        try
        {
            var visit = await _db.VisitReserve.Query()
                .Include(v => v.VisitApprovals)
                .FirstOrDefaultAsync(v => v.VisitReserveId == visitReserveId);

            if (visit == null) return false;

            // 현재 단계의 결재 항목 업데이트
            var approval = await _db.VisitApprovals.Query()
                .FirstOrDefaultAsync(a => a.ApproverUserId == approverUserId
                                          && a.StepOrder == visit.CurrentApprovalStep);

            if (approval == null) return false;

            approval.DecisionCode = "APPROVED";
            approval.DecidedAt = DateTime.UtcNow;
            approval.Comment = comment;
            _db.VisitApprovals.Update(approval);

            // 다음 단계 여부 확인
            var nextStep = visit.CurrentApprovalStep + 1;
            var hasNextStep = visit.VisitApprovals.Any(a => a.StepOrder == nextStep);

            if (hasNextStep)
            {
                visit.CurrentApprovalStep = nextStep;
                // StatusCode는 PENDING 유지
            }
            else
            {
                // 모든 결재 완료
                visit.StatusCode = "APPROVED";
                visit.ApprovedAt = DateTime.UtcNow;
            }

            _db.VisitReserve.Update(visit);
            await _db.SaveChangesAsync();

            return true;
        }
        catch (DbUpdateException ex)
        {
            throw new InvalidOperationException("승인 처리 중 오류가 발생했습니다.", ex);
        }
        catch (Exception ex) when (ex is not InvalidOperationException)
        {
            throw new InvalidOperationException("승인 처리 중 알 수 없는 오류가 발생했습니다.", ex);
        }
    }
    
    /// <summary>
    /// 방문신청 결재 반려
    /// </summary>
    /// <param name="visitReserveId"></param>
    /// <param name="approverUserId"></param>
    /// <param name="rejectReason"></param>
    /// <returns></returns>
    public async Task<bool> RejectVisitAsync(int visitReserveId, int approverUserId, string rejectReason)
    {
        try
        {
            var visit = await _db.VisitReserve.Query()
                .FirstOrDefaultAsync(v => v.VisitReserveId == visitReserveId);

            if (visit == null) return false;

            var approval = await _db.VisitApprovals.Query()
                .FirstOrDefaultAsync(a => a.ApproverUserId == approverUserId 
                                          && a.StepOrder == visit.CurrentApprovalStep);

            if (approval == null) return false;

            approval.DecisionCode = "REJECTED";
            approval.DecidedAt = DateTime.UtcNow;
            approval.Comment = rejectReason;
            _db.VisitApprovals.Update(approval);

            visit.StatusCode = "REJECTED";
            visit.RejectedAt = DateTime.UtcNow;
            visit.RejectReason = rejectReason;
            visit.RejectedByUserId = approverUserId;
            _db.VisitReserve.Update(visit);

            await _db.SaveChangesAsync();
            return true;
        }
        catch (DbUpdateException ex)
        {
            throw new InvalidOperationException("반려 처리 중 오류가 발생했습니다.", ex);
        }
        catch (Exception ex) when (ex is not InvalidOperationException)
        {
            throw new InvalidOperationException("반려 처리 중 알 수 없는 오류가 발생했습니다.", ex);
        }
    }
    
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
        ApprovedAt = v.ApprovedAt,
        RejectedAt  =  v.RejectedAt,
        RejectReason =  v.RejectReason,
        CompletedAt =   v.CompletedAt,
        GuestName =  v.GuestName,
        GuestEmail = v.GuestEmail,
        GuestMobile =  v.GuestMobile,
        InsertDate =  v.InsertDate,
    };

    private static VisitorDto ToVisitorDto(Visitor v) => new()
    {
        VisitorId = v.VisitorId,
        Name =  v.Name,
        Email = v.Email,
        Mobile = v.Mobile,
    };

    private static string CreateToken()
    {
        var bytes = new byte[32];
        RandomNumberGenerator.Fill(bytes);
        var rawToken = Convert.ToBase64String(bytes).Replace("+", "-").Replace("/", "_").TrimEnd('=');

        return rawToken;
    }
}
