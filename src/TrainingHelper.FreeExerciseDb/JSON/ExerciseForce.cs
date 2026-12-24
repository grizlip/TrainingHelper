using System.Text.Json.Serialization;

namespace TrainingHelper.FreeExerciseDb.JSON;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum ExerciseForce
{
    [JsonStringEnumMemberName("static")]
    Static,

    [JsonStringEnumMemberName("pull")]
    Pull,

    [JsonStringEnumMemberName("push")]
    Push
}
