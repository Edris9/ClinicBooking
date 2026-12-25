using System.Net.Http.Json;
using System.Text.Json;

namespace ClinicBooking.Ai;

public class TextAdjustService
{
    private readonly HttpClient _http;
    private readonly string _systemPrompt;

    public TextAdjustService(HttpClient http)
    {
        _http = http;
        var path = Path.Combine(AppContext.BaseDirectory, "TextAdjustmentModelSkills.md");
        _systemPrompt = File.ReadAllText(path);
    }

    public async Task<string> AdjustAsync(string text)
    {
        var res = await _http.PostAsJsonAsync("/api/chat", new
        {
            model = "gemma3:4b",
            stream = false,
            keep_alive = "30m",
            messages = new[]
            {
                new { role = "system", content = _systemPrompt },
                new { role = "user", content = text }
            }
        });

        res.EnsureSuccessStatusCode();

        var json = await res.Content.ReadFromJsonAsync<JsonElement>();
        return json.GetProperty("message").GetProperty("content").GetString()!;
    }
}