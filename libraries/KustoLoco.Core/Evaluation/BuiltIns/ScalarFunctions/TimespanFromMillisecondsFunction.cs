using System;

namespace KustoLoco.Core.Evaluation.BuiltIns.Impl;

[KustoImplementation(Keyword = "timespan_from_milliseconds")]
internal partial class TimespanFromMillisecondsFunction
{
    private static TimeSpan Impl(double milliseconds)
        => TimeSpan.FromMilliseconds(milliseconds);
}
