using System;

namespace KustoLoco.Core.Evaluation.BuiltIns.Impl;

[KustoImplementation(Keyword = "timespan_from_microseconds")]
internal partial class TimespanFromMicrosecondsFunction
{
    private static TimeSpan Impl(long microseconds)
        => TimeSpan.FromTicks(checked(microseconds * 10));
}
