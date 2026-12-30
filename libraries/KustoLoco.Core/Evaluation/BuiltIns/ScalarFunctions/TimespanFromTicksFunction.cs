using System;

namespace KustoLoco.Core.Evaluation.BuiltIns.Impl;

[KustoImplementation(Keyword = "timespan_from_ticks")]
internal partial class TimespanFromTicksFunction
{
    private static TimeSpan Impl(long ticks)
        => TimeSpan.FromTicks(ticks);
}
