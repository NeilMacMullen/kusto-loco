using System;
using System.Globalization;

namespace KustoLoco.Core.Evaluation.BuiltIns.Impl;

[KustoImplementation(Keyword = "Functions.WeekOfYear")]
internal partial class WeekOfYearFunction
{
    private static int Impl(DateTime dateTime) => ISOWeek.GetWeekOfYear(dateTime);
}
