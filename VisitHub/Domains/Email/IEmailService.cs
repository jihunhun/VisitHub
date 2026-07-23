namespace VisitHub.Domains.Email;

public interface IEmailService
{
    /// <summary>
    /// 이메일 인증코드 생성 및 전송
    /// </summary>
    /// <param name="email"></param>
    /// <param name="purpose"></param>
    /// <param name="userId"></param>
    /// <param name="visitReserveId"></param>
    /// <returns></returns>
    Task SendCodeAsync(string email, EmailPurposeCode purpose, int? userId = null, int? visitReserveId = null);
    
    /// <summary>
    /// 이메일 인증코드 전송 템플릿
    /// </summary>
    /// <param name="toEmail"></param>
    /// <param name="code"></param>
    /// <returns></returns>
    Task SendVerificationCodeAsync(string toEmail, string code);

    /// <summary>
    /// 이메일 인증코드 생성
    /// </summary>
    /// <param name="userId"></param>
    /// <param name="purpose"></param>
    /// <param name="visitReserveId"></param>
    /// <returns></returns>
    Task<string> CreateVerificationCodeAsync(string email, EmailPurposeCode purpose, int? userId,int? visitReserveId);

    /// <summary>
    /// 이메일 인증코드 확인
    /// </summary>
    /// <param name="email"></param>
    /// <param name="code"></param>
    /// <param name="purposeCode"></param>
    /// <returns></returns>
    Task<bool> VerifycationCodeAsync(string email, string code, EmailPurposeCode purposeCode);
}