using System;
using System.Collections.Generic;

namespace TrainingHelper.App.Models;

internal record RoundDefinition(TimeSpan Interval, TimeSpan Break, bool Work, int Repetitions, IEnumerable<string> RoundImagesPaths);
