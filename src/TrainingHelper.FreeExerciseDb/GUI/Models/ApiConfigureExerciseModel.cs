using System.Runtime.Caching;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Serialization;
using NLog;
using TrainingHelper.FreeExerciseDb.JSON;

namespace TrainingHelper.FreeExerciseDb.GUI.Models;

internal sealed class ApiConfigureExerciseModel : IConfigureExerciseModel
{
    private readonly HttpClient _httpClient;
    private readonly Uri _baseUri;

    private readonly JsonSerializerOptions jsonSerializerOptions = new JsonSerializerOptions
    {
        PropertyNameCaseInsensitive = true,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Skip
    };

    private static readonly Logger _logger = LogManager.GetCurrentClassLogger();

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
            var exercise = await JsonSerializer.DeserializeAsync<Exercise>(response.Content.ReadAsStream(ct), jsonSerializerOptions, ct);
            if (exercise is not null)
            {
                ObjectCache cache = MemoryCache.Default;
                var images = cache[exercise.Id] as IEnumerable<string>;
                if (images != null)
                {
                    _logger.Trace("Returning cached images for exercise {ExerciseId}", exercise.Id);
                    foreach (var image in images)
                    {
                        yield return image;
                    }
                    yield break;
                }

                List<string> downloadedImages = [];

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
                        _logger.Warn(ex, $"Failed to download image {image}");
                        File.Delete(tmpFile);
                    }

                    if (isDownloaded)
                    {
                        downloadedImages.Add(tmpFile);
                        yield return tmpFile;
                    }
                }
                if (downloadedImages.Count > 0)
                {
                    var policy = new CacheItemPolicy
                    {
                        AbsoluteExpiration = DateTimeOffset.Now.AddMinutes(20)
                    };
                    policy.ChangeMonitors.Add(new HostFileChangeMonitor(downloadedImages));

                    cache.Set(exercise.Id, downloadedImages, policy);
                }
            }
            else
            {
                _logger.Warn($"Response is not {nameof(Exercise)}");
            }
        }
        else
        {
            _logger.Warn($"Response is not OK. StatusCode: {response.StatusCode}");
        }
    }

    public async IAsyncEnumerable<(string Name, string ExerciseId)> GetExercises([EnumeratorCancellation] CancellationToken ct)
    {
        int currentPageId = 0;

        while (true)
        {
            currentPageId++;
            var query = new Uri(_baseUri, $"api/exercises?page={currentPageId}");
            using var request = new HttpRequestMessage(HttpMethod.Get, query);
            using var response = await _httpClient.SendAsync(request, ct);

            if (response.IsSuccessStatusCode)
            {
                var currentPage = await JsonSerializer.DeserializeAsync<SinglePage>(response.Content.ReadAsStream(ct), jsonSerializerOptions, ct);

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
                    _logger.Warn($"Response is not {nameof(SinglePage)}");
                    break;
                }
            }
            else
            {
                _logger.Warn($"Response is not OK. StatusCode: {response.StatusCode}");
                break;
            }
        }
    }

    internal sealed class SinglePage
    {
        public int Total
        {
            get; set;
        }
        public int Page
        {
            get; set;
        }
        public int PageSize
        {
            get; set;
        }
        public List<Exercise> Data { get; set; } = [];
    }
}
