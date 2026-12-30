using System;

namespace KustoLoco.Core.Evaluation.BuiltIns.Impl;

[KustoImplementation(Keyword = "timespan_from_seconds")]
internal partial class TimespanFromSecondsFunction
{
    private static TimeSpan Impl(double seconds)
        => TimeSpan.FromSeconds(seconds);
}
