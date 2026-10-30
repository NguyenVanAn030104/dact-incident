using System.Net.Http.Json;
using System.Text.Json;
using Dact.Domain;
using Dact.Domain.Entities;
using Dact.Infrastructure;

namespace Dact.Api.Services;

public class AiAnalysisService
{
    private readonly HttpClient _http;
    private readonly IConfiguration _config;
    private readonly AppDbContext _db;
    private readonly ILogger<AiAnalysisService> _log;

    public AiAnalysisService(HttpClient http, IConfiguration config, AppDbContext db, ILogger<AiAnalysisService> log)
    {
        _http = http;
        _http.Timeout = TimeSpan.FromSeconds(40);
        _config = config;
        _db = db;
        _log = log;
    }

    public async Task ApplyAsync(Incident incident, byte[] image, string mime)
    {
        var key = _config["Gemini:ApiKey"];
        if (string.IsNullOrWhiteSpace(key))
        {
            incident.AiStatus = "Skipped";
            await _db.SaveChangesAsync();
            return;
        }

        try
        {
            var model = _config["Gemini:Model"] ?? "gemini-2.5-flash";
            var prompt =
$@"Bạn là trợ lý tiếp nhận sự cố cơ sở vật chất của một trường đại học.
Người dùng đã chọn loại: {incident.Category}. Ghi chú của người dùng: ""{incident.Description ?? "(không có)"}"".
Hãy xem ảnh và trả về DUY NHẤT một JSON với các trường:
- ""is_incident"": true nếu ảnh thể hiện một sự cố hư hỏng/mất vệ sinh/nguy hiểm, false nếu không.
- ""category"": một trong WaterLeak, Electrical, Furniture, Sanitation, DoorLock, WallCeiling, FireSmoke, Other.
- ""matches_note"": true nếu ảnh khớp với ghi chú người dùng, false nếu mâu thuẫn, null nếu không có ghi chú.
- ""severity"": Low, Medium, High hoặc Critical (Critical nếu có nguy cơ cháy nổ, điện giật, ngập nặng, sập đổ).
- ""confidence"": số từ 0 đến 1.
- ""reason"": một câu tiếng Việt ngắn giải thích.";

            var body = new
            {
                contents = new[]
                {
                    new
                    {
                        parts = new object[]
                        {
                            new { text = prompt },
                            new { inline_data = new { mime_type = mime, data = Convert.ToBase64String(image) } }
                        }
                    }
                },
                generationConfig = new { responseMimeType = "application/json", temperature = 0.2 }
            };

            using var req = new HttpRequestMessage(HttpMethod.Post,
                $"https://generativelanguage.googleapis.com/v1beta/models/{model}:generateContent");
            req.Headers.Add("x-goog-api-key", key);
            req.Content = JsonContent.Create(body);

            using var res = await _http.SendAsync(req);
            var raw = await res.Content.ReadAsStringAsync();
            if (!res.IsSuccessStatusCode)
            {
                _log.LogWarning("Gemini loi {Code}: {Body}", (int)res.StatusCode, raw);
                incident.AiStatus = "Failed";
                await _db.SaveChangesAsync();
                return;
            }

            using var doc = JsonDocument.Parse(raw);
            var text = doc.RootElement.GetProperty("candidates")[0]
                .GetProperty("content").GetProperty("parts")[0].GetProperty("text").GetString();
            using var j = JsonDocument.Parse(text!);
            var r = j.RootElement;

            var isIncident = !r.TryGetProperty("is_incident", out var ii) || ii.ValueKind != JsonValueKind.False;
            var conf = r.TryGetProperty("confidence", out var cf) && cf.ValueKind == JsonValueKind.Number ? cf.GetDouble() : 0;
            incident.AiConfidence = (float)conf;
            incident.AiReason = r.TryGetProperty("reason", out var rs) ? rs.GetString() : null;

            if (r.TryGetProperty("matches_note", out var mn))
                incident.AiMatch = mn.ValueKind == JsonValueKind.True ? true
                                 : mn.ValueKind == JsonValueKind.False ? false : null;
            if (!isIncident)
            {
                incident.AiMatch = false;
                incident.AiReason = "Ảnh có vẻ không phải sự cố. " + incident.AiReason;
            }

            if (r.TryGetProperty("category", out var ct) &&
                Enum.TryParse<IncidentCategory>(ct.GetString(), true, out var cat))
            {
                incident.AiCategory = cat;
                if (conf >= 0.6 && isIncident) incident.Category = cat;
            }
            if (r.TryGetProperty("severity", out var sv) &&
                Enum.TryParse<IncidentSeverity>(sv.GetString(), true, out var sev) && isIncident)
                incident.Severity = sev;

            incident.AiStatus = "Done";
            await _db.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            _log.LogWarning(ex, "Phan tich AI that bai");
            incident.AiStatus = "Failed";
            await _db.SaveChangesAsync();
        }
    }
}
