using System.Threading;

namespace TDengine.Driver
{
    internal static class WebSocketBackground
    {
        // Use only around synchronous startup, never across an await. Long-lived
        // work must not retain the opening request's AsyncLocal values.
        internal static AsyncFlowControl? SuppressContextFlow()
        {
            if (ExecutionContext.IsFlowSuppressed())
                return null;

            return ExecutionContext.SuppressFlow();
        }
    }
}
