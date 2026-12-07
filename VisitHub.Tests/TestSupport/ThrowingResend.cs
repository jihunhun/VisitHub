using System.Reflection;
using Resend;

namespace VisitHub.Tests.TestSupport;

/// <summary>모든 호출에서 발송 실패 예외를 던지는 IResend (멤버가 많아 DispatchProxy로 생성)</summary>
public class ThrowingResend : DispatchProxy
{
    public static IResend Create() => DispatchProxy.Create<IResend, ThrowingResend>();

    protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
        => throw new HttpRequestException("resend unavailable");
}
