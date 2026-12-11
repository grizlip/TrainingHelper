using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Serialization;
using NLog;
using TrainingHelper.FreeExerciseDb.JSON;

namespace TrainingHelper.FreeExerciseDb.GUI.Models;

internal class ApiConfigureExerciseModel : IConfigureExerciseModel
{
    private readonly HttpClient _httpClient;
    private readonly Uri _baseUri;

    private readonly JsonSerializerOptions jsonSerializerOptions = new JsonSerializerOptions
    {
        PropertyNameCaseInsensitive = true,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Skip
    };

    private static readonly ILogger logger = LogManager.GetCurrentClassLogger();

    public ApiConfigureExerciseModel(HttpClient httpClient, string apiUrl)
    {
        _httpClient = httpClient;
        _baseUri = new Uri(apiUrl);
    }

    public async IAsyncEnumerable<string> GetExerciseImages(string exerciseId, [EnumeratorCancellation] CancellationToken ct)
    {
        var query = new Uri(_baseUri, $"api/exercises/{exerciseId}");
        using var request = new HttpRequestMessage(HttpMethod.Get, query);
        using var response = await _httpClient.SendAsync(request, ct);

        if (response.IsSuccessStatusCode)
        {
            var exercise = await JsonSerializer.DeserializeAsync<Exercise>(response.Content.ReadAsStream(), jsonSerializerOptions, ct);
            if (exercise is not null)
            {
                foreach (var image in exercise.Images)
                {
                    string tmpFile = Path.GetTempFileName();
                    bool isDownloaded = false;
                    try
                    {
                        using var httpResponseStream = await _httpClient.GetStreamAsync(image, ct);
                        using var fileStream = new FileStream(tmpFile, FileMode.Create, FileAccess.Write, FileShare.None);
                        await httpResponseStream.CopyToAsync(fileStream, ct);
                        isDownloaded = true;
                    }
                    catch (OperationCanceledException)
                    {
                        File.Delete(tmpFile);
                        throw;
                    }
                    catch (Exception ex)
                    {
                        logger.Warn(ex, $"Failed to download image {image}");
                        File.Delete(tmpFile);
                    }

                    if (isDownloaded)
                    {
                        yield return tmpFile;
                    }
                }
            }
            else
            {
                logger.Warn($"Response is not {nameof(Exercise)}");
            }
        }
        else
        {
            logger.Warn($"Response is not OK. StatusCode: {response.StatusCode}");
        }
    }

    public async IAsyncEnumerable<(string Name, string ExerciseId)> GetExercises([EnumeratorCancellation] CancellationToken ct)
    {
        int currentPageId = 0;
        
        while(true)
        {
            currentPageId++;
            var query = new Uri(_baseUri, $"api/exercises?page={currentPageId}");
            using var request = new HttpRequestMessage(HttpMethod.Get, query);
            using var response = await _httpClient.SendAsync(request, ct);

            if (response.IsSuccessStatusCode)
            {
                var currentPage = await JsonSerializer.DeserializeAsync<SinglePage>(response.Content.ReadAsStream(), jsonSerializerOptions, ct);

                if (currentPage is not null)
                {
                    foreach (var exercise in currentPage.Data)
                    {
                        ct.ThrowIfCancellationRequested();
                        yield return (exercise.Name, exercise.Id);
                    }

                    if (currentPage.Page * currentPage.PageSize >= currentPage.Total)
                    {
                        break;
                    }
                }
                else
                {
                    logger.Warn($"Response is not {nameof(SinglePage)}");
                    break;
                }
            }
            else
            {
                logger.Warn($"Response is not OK. StatusCode: {response.StatusCode}");
                break;
            }
        }
    }

    internal class SinglePage
    {
        public int Total { get; set; } = 0;
        public int Page { get; set; } = 0;
        public int PageSize { get; set; } = 0;
        public List<Exercise> Data { get; set; } = [];
    }
}