namespace VisitHub.Domains.Email;

/// <summary>
/// 알림 메일 백그라운드 발송 작업.
/// 10초마다 EmailOutbox의 발송 대기(QUEUED) 메일을 최대 20건씩 발송한다.
/// (단일 서버 실행 전제: 여러 서버에서 동시에 실행하면 중복 발송될 수 있음)
/// </summary>
public class EmailOutboxWorker : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(10);
    private const int BatchSize = 20;

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<EmailOutboxWorker> _logger;

    public EmailOutboxWorker(IServiceScopeFactory scopeFactory, ILogger<EmailOutboxWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval);

        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                // IEmailService/IUnitOfWork는 Transient라 주기마다 새 범위에서 생성
                using var scope = _scopeFactory.CreateScope();
                var emailService = scope.ServiceProvider.GetRequiredService<IEmailService>();

                var count = await emailService.SendQueuedEmailsAsync(BatchSize, stoppingToken);
                if (count > 0)
                    _logger.LogInformation("알림 메일 {Count}건 발송 처리", count);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                // 예외가 나도 작업은 멈추지 않고 다음 주기에 다시 시도
                _logger.LogError(ex, "알림 메일 발송 처리 중 오류가 발생했습니다.");
            }
        }
    }
}
