using System.Text.Json.Serialization;

namespace TrainingHelper.FreeExerciseDb.JSON;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum ExerciseMechanic
{
    [JsonStringEnumMemberName("isolation")]
    Isolation,

    [JsonStringEnumMemberName("compound")]
    Compound
}
