using System.Text.Json.Serialization;

namespace TrainingHelper.FreeExerciseDb.JSON;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum ExerciseLevel
{
    [JsonStringEnumMemberName("beginner")]
    Beginner,

    [JsonStringEnumMemberName("intermediate")]
    Intermediate,

    [JsonStringEnumMemberName("expert")]
    Expert
}
