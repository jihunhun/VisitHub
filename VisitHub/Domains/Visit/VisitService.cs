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
    /// 방문 유형 조회
    /// </summary>
    /// <returns></returns>
    public async Task<List<VisitorTypeDto>> GetVisitorTypesAsync()
    {
        var visitorTypes = await _db.VisitorTypes.Query().ToListAsync();
        
        return visitorTypes.Select(ToVisitorTypeDto).ToList();
    }
    
    /// <summary>
    /// 최근 방문신청 정보 조회
    /// </summary>
    /// <param name="visitReserveId"></param>
    /// <returns></returns>
    public async Task<VisitReserveDto?> GetVisitDetailAsync(int visitReserveId)
    {
        var visitReserve = await _db.VisitReserve.Query()
            .FirstOrDefaultAsync(r => r.VisitReserveId == visitReserveId);

        var result = new VisitReserveDto()
        {
            Purpose = visitReserve.Purpose,
            VisitLocation = visitReserve.VisitLocation,
            StartVisitDate = visitReserve.StartVisitDate,
            EndVisitDate = visitReserve.EndVisitDate,
        };
        
        return result;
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
            var visitorEntitys = new List<Visitor>();

            foreach (var (v, i) in model.Visitors.Select((v, i) => (v, i)))
            {
                Visitor? visitor = null;

                if (applicantUserId != null && i == 0)
                {
                    visitor = await _db.Visitors.Query()
                        .Where(v => v.UserId == applicantUserId)
                        .FirstOrDefaultAsync();

                    if (visitor == null)
                    {
                        visitor = new Visitor
                        {
                            Name = v.Name,
                            Email = v.Email,
                            Mobile = v.Mobile,
                            BirthDate = v.BirthDate,
                            InsertDate = DateTime.UtcNow,
                        };

                        await _db.Visitors.AddAsync(visitor); // context에 추가만
                    }

                    visitorEntitys.Add(visitor);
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

                    await _db.Visitors.AddAsync(visitor); // context에 추가만
                    visitorEntitys.Add(visitor);
                }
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
                GuestAccessTokenHash = applicantUserId == null ? _hashProvider.ComputeHash(CreateToken()) : null,
                GuestTokenExpiresAt = applicantUserId == null ? model.StartVisitDate.Date.AddDays(-1) : null,
                CurrentApprovalStep = finalStatus == "PENDING" ? 1 : 0,
                RequiredApprovalCount = approvalLines.Count,
                InsertDate = DateTime.UtcNow,
            };

            await _db.VisitReserve.AddAsync(visitReserve); // context에 추가만

            // 3. VisitReserveVisitor 생성
            foreach (var (v, i) in visitorEntitys.Select((v, i) => (v, i)))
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
            }

            ;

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

    public Task UpdateVisitAsync(int visitReserveId, VisitApplyModel model, string statusCode)
    {
        return null;
    }
    
    /// <summary>
    /// Entity => Dto 변환 메서드
    /// </summary>
    private static VisitorTypeDto ToVisitorTypeDto(VisitorType v) => new()
    {
        VisitorTypeId =  v.VisitorTypeId,
        TypeName = v.VisitorTypeName,
    };

    private static string CreateToken()
    {
        var bytes = new byte[32];
        RandomNumberGenerator.Fill(bytes);
        var rawToken = Convert.ToBase64String(bytes).Replace("+", "-").Replace("/", "_").TrimEnd('=');

        return rawToken;
    }
}
