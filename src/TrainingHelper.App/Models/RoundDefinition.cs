using System;
using System.Collections.Generic;

namespace TrainingHelper.App.Models;

internal class RoundDefinition
{
    public TimeSpan Interval { get; init; }
    public TimeSpan Break { get; init; }
    public bool Work { get; init; }
    public int Repetitions { get; init; }
    public required IEnumerable<string> RoundImagesPaths { get; init; }
}