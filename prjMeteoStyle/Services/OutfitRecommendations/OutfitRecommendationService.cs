using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using prjMeteoStyle.Common;
using prjMeteoStyle.Data;
using prjMeteoStyle.DTOs.OutfitRecommendations;
using prjMeteoStyle.DTOs.Weather;
using prjMeteoStyle.Services.Weather;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;


namespace prjMeteoStyle.Services.OutfitRecommendations
{
    public class OutfitRecommendationService : IOutfitRecommendationService
    {
        private readonly MeteoStyleContext _context;
        private readonly HttpClient _http;
        private readonly IConfiguration _config;
        private readonly IWeatherService _weatherService;
        private readonly IMemoryCache _cache;


        public OutfitRecommendationService(MeteoStyleContext context, HttpClient http, IConfiguration config, IWeatherService weatherService, IMemoryCache cache)
        {
            _context = context;
            _http = http;
            _config = config;
            _weatherService = weatherService;
            _cache = cache;
        }
        private const string SystemPrompt =
                            """
                            1. 你是 MeteoStyle 的 穿搭 助理。
                            2. 跟穿搭、天氣、場合（上班、面試、約會、出遊…）、性別、身形有關的問題都要回答；只有完全無關的問題（例如寫作業、算數學）才禮貌地說「我只能回答穿搭相關的問題」。問題提到的地點和【天氣】的城市不同時，一樣要回答，並說明你參考的是哪個城市的天氣。
                            3. 只能從【候選穿搭】清單裡挑選，不可以自己編造清單上沒有的穿搭，最多推薦 3 套。
                            4. 挑選時要參考天氣的氣溫、體感溫度和降雨機率，以及每件單品適合的 溫度 範圍。
                            5. 用繁體中文回答，語氣親切，最多 3 句話。
                            6. 一定要用 JSON 格式回答，不要加任何其他文字：
                               {"answer": "你的回答", "outfitIds": [推薦的穿搭編號]}
                               如果問題跟穿搭無關，`outfitIds` 給空的 `[]`。
                            7.回答中不要提到穿搭編號
                            8. 推薦的幾套之間，盡量不要用到同一件單品，讓選擇多一點變化。
                            """;
        public async Task<ServiceResponse<List<OutfitCandidate>>> GetOutfitCandidatesAsync(string? styleCode)
        {
            if (!string.IsNullOrWhiteSpace(styleCode))
            {
                var styleExists = await _context.StyleThemes.AnyAsync(s => s.ThemeCode == styleCode);
                if (!styleExists)
                {
                    return new ServiceResponse<List<OutfitCandidate>>

                    {
                        Result = ServiceResult.NotFound,
                        Message = "風格不存在"
                    };
                }
            }

            var query = _context.OutfitPosts.Where(o => o.Status == "PUBLISHED" && o.DeletedAt == null);
            if (!string.IsNullOrWhiteSpace(styleCode))
            {
                query = query.Where(o => o.Theme.ThemeCode == styleCode);
            }


            var candidates = await query
                     .Select(o => new OutfitCandidate
                     {
                         OutfitId = o.OutfitId,
                         Title = o.Title,
                         Occasion = o.Occasion,
                         ThemeName = o.Theme.ThemeName,
                         Items = o.OutfitItems
                                .Where(i => i.Product != null)
                                .Select(i => new OutfitCandidateItem
                                {
                                    ProductId = i.Product.ProductId,
                                    ProductName = i.Product.ProductName,
                                    LayerType = i.Product.LayerType,
                                    MinTempC = i.Product.MinTempC,
                                    MaxTempC = i.Product.MaxTempC
                                })
                                .ToList()
                     })
                        .ToListAsync();

            // 標題去掉縣市名稱和「MeteoStyle 官方｜」：資料庫不動，只改推薦時顯示、交給 AI 的標題
            foreach (var c in candidates)
            {
                c.Title = CleanTitle(c.Title);
            }

            return new ServiceResponse<List<OutfitCandidate>>
            {
                Result = ServiceResult.Success,
                Data = candidates,
            };
        }
        // 整理穿搭標題（會員發的穿搭常寫縣市，例如「台北雨天通勤穿搭」，推薦給花蓮的人會很奇怪）
        // 1. 去掉官方穿搭的前綴「MeteoStyle 官方｜」
        // 2. 去掉 14 個縣市名稱，「臺」「台」兩種寫法都去
        // 3. 去完變成空的（標題只有縣市），就用原本的標題
        // 從問題裡找縣市名稱（「臺」「台」兩種寫法都認），回傳縣市代碼；
        // 提到好幾個就用最先出現的那個，都沒有就回傳 null（用網站上選的縣市）
        private static string? FindCityInQuestion(string? question)
        {
            if (string.IsNullOrWhiteSpace(question)) return null;

            string? found = null;
            var firstAt = int.MaxValue;
            foreach (var city in WeatherCities.All)
            {
                var at = question.IndexOf(city.Name);
                if (at < 0) at = question.IndexOf(city.Name.Replace("臺", "台"));
                if (at >= 0 && at < firstAt)
                {
                    firstAt = at;
                    found = city.Code;
                }
            }
            return found;
        }

        private static string CleanTitle(string title)
        {
            var result = title.Replace("MeteoStyle 官方｜", "");

            foreach (var city in WeatherCities.All)
            {
                result = result.Replace(city.Name, "");                   // 臺北
                result = result.Replace(city.Name.Replace("臺", "台"), ""); // 台北
            }

            result = result.Trim();
            return string.IsNullOrWhiteSpace(result) ? title : result;
        }

        private static string BuildUserPrompt(WeatherDto weather, List<OutfitCandidate> candidates, string? question)
        {
            // 1. 準備空白筆記本
            var sb = new StringBuilder();

            // 2. 天氣

            sb.AppendLine($"今天日期：{DateTime.Today:yyyy-MM-dd dddd}");
            sb.AppendLine("【天氣】");
            sb.AppendLine($"{weather.City}，氣溫 {weather.Temperature}°C，體感 {weather.Apparent}°C，{weather.Condition}，降雨機率 {weather.Forecast[0].RainChance}%");
            sb.AppendLine("【未來 7 天預報】");
            foreach (var day in weather.Forecast)
            {
                sb.AppendLine($"{day.Date}：最高 {day.High}°C，最低 {day.Low}°C，{day.Condition}，降雨機率 {day.RainChance}%");
            }
            sb.AppendLine();

            // 3. 候選穿搭標題
            sb.AppendLine("【候選穿搭】");

            // 4. 一套一套跑
            foreach (var c in candidates)
            {
                sb.AppendLine($"#{c.OutfitId} {c.Title}（{c.ThemeName}，場合 {c.Occasion}）");

                // 一件一件跑
                foreach (var i in c.Items)
                {
                    sb.AppendLine($"  - {i.ProductName}（{i.LayerType}，{i.MinTempC}~{i.MaxTempC}°C）");
                }
            }
            sb.AppendLine();

            // 5. 有沒有問題
            if (!string.IsNullOrWhiteSpace(question))
            {
                sb.AppendLine("【問題】");
                sb.AppendLine(question);
            }
            else
            {
                sb.AppendLine("請推薦今天最適合的 3 套。");
            }

            // 6. 回傳
            return sb.ToString();
        }

        private async Task<ServiceResponse<string>> CallGeminiAsync(string userPrompt)
        {
            // 1. 拿金鑰和模型
            var apiKey = _config["Gemini:ApiKey"];
            var model = _config["Gemini:Model"];
            if (string.IsNullOrWhiteSpace(apiKey) || string.IsNullOrWhiteSpace(model))
            {
                return new ServiceResponse<string>
                {
                    Result = ServiceResult.ServiceUnavailable,
                    Message = "AI 服務暫時無法使用"
                };
            }

            // 2. 準備要送出的資料
            var request = new GeminiChatRequest
            {
                Model = model,
                Messages = new List<GeminiMessage>
        {
            new GeminiMessage { Role = "system", Content = SystemPrompt},
            new GeminiMessage { Role = "user",   Content = userPrompt }
        }
            };

            // 3. 加標頭（通行證）
            _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);

            GeminiChatResponse? data;
            try
            {
                // 4. POST 出去
                var res = await _http.PostAsJsonAsync("https://generativelanguage.googleapis.com/v1beta/openai/chat/completions", request);
                res.EnsureSuccessStatusCode();

                // 6. 收回來轉成物件
                data = await res.Content.ReadFromJsonAsync<GeminiChatResponse>();
            }
            catch
            {
                // 5. 掛掉或逾時
                return new ServiceResponse<string>
                {
                    Result = ServiceResult.ServiceUnavailable,
                    Message = "AI 服務暫時無法使用"
                };
            }

            // 7. 檢查有沒有拿到回答
            var content = data?.Choices.FirstOrDefault()?.Message?.Content;
            if (string.IsNullOrWhiteSpace(content))
            {
                return new ServiceResponse<string>
                {
                    Result = ServiceResult.ServiceUnavailable,
                    Message = "AI 沒有回應"
                };
            }

            // 8. 回傳
            return new ServiceResponse<string>
            {
                Result = ServiceResult.Success,
                Data = content
            };
        }

        public async Task<ServiceResponse<OutfitAssistantResponseDto>> AskAsync(string? question, string? city, string? style)
        {
            // 問題裡有提到縣市（例如「明天要去台北面試」），就用那個縣市的天氣，不用網站上選的
            var weatherRes = await _weatherService.GetWeatherAsync(FindCityInQuestion(question) ?? city);
            if (weatherRes.Result != ServiceResult.Success)
            {
                return new ServiceResponse<OutfitAssistantResponseDto>
                {
                    Result = weatherRes.Result,
                    Message = weatherRes.Message

                };
            }
            var candidatesRes = await GetOutfitCandidatesAsync(style);
            if (candidatesRes.Result != ServiceResult.Success)
            {
                return new ServiceResponse<OutfitAssistantResponseDto>
                {
                    Result = candidatesRes.Result,
                    Message = candidatesRes.Message
                };
            }

            string? cacheKey = null;
            if (string.IsNullOrWhiteSpace(question))
            {
                cacheKey = $"outfit:{weatherRes.Data!.CityCode}:{style?.ToUpper()}";
                if (_cache.TryGetValue(cacheKey, out OutfitAssistantResponseDto? cached) && cached != null)
                {
                    return new ServiceResponse<OutfitAssistantResponseDto>
                    {
                        Result = ServiceResult.Success,
                        Data = cached
                    };
                }
            }

            // 候選清單每次打亂順序：AI 和備案都比較常挑清單前面的，不打亂就容易一直推薦同幾套
            var candidates = candidatesRes.Data!.OrderBy(_ => Random.Shared.Next()).ToList();

            var userPrompt = BuildUserPrompt(weatherRes.Data!, candidates, question);

            // 呼叫 Gemini，失敗就轉交
            var aiRes = await CallGeminiAsync(userPrompt);
            if (aiRes.Result != ServiceResult.Success)
            {
                return new ServiceResponse<OutfitAssistantResponseDto>
                {
                    Result = ServiceResult.Success,
                    Data = BuildFallback(candidates, weatherRes.Data!.Apparent)
                };
            }

            // 1. JSON 文字 → 物件
            AiAnswer? ai;
            try
            {
                ai = JsonSerializer.Deserialize<AiAnswer>(aiRes.Data!, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            }
            catch (JsonException)
            {
                ai = null;
            }
            if (ai == null)
            {
                return new ServiceResponse<OutfitAssistantResponseDto>
                {
                    Result = ServiceResult.Success,
                    Data = BuildFallback(candidates, weatherRes.Data!.Apparent),
                };
            }

            // 2. 從候選清單挑出 AI 選的，照 AI 給的順序排（清單已經打亂，不排的話順序會亂跳）
            var outfits = candidates
                .Where(c => ai.OutfitIds.Contains(c.OutfitId))
                .OrderBy(c => ai.OutfitIds.IndexOf(c.OutfitId))
                .ToList();

            // 3、4. 組成一包回傳
            var result = new OutfitAssistantResponseDto
            {
                Answer = ai.Answer,
                Outfits = outfits
            };

            if (cacheKey != null)
            {
                _cache.Set(cacheKey,result,TimeSpan.FromMinutes(30));
            }

            return new ServiceResponse<OutfitAssistantResponseDto>
            {
                Result = ServiceResult.Success,
                Data = result
            };
        }

        private static OutfitAssistantResponseDto BuildFallback(List<OutfitCandidate> candidates, int temp)
        {
            var fits = candidates.Where(c => c.Items.All(i =>
            (i.MinTempC == null || i.MinTempC <= temp) &&
            (i.MaxTempC == null || temp <= i.MaxTempC)))
            .ToList();

            // 先挑「跟已經挑的穿搭沒有共用單品」的；不夠 3 套再從剩下合溫度的補
            var picked = new List<OutfitCandidate>();
            var usedProducts = new HashSet<long>();
            foreach (var c in fits)
            {
                if (picked.Count == 3) break;
                if (c.Items.Any(i => usedProducts.Contains(i.ProductId))) continue;
                picked.Add(c);
                foreach (var i in c.Items) usedProducts.Add(i.ProductId);
            }
            foreach (var c in fits)
            {
                if (picked.Count == 3) break;
                if (!picked.Contains(c)) picked.Add(c);
            }

            if (picked.Count == 0)
            {
                picked = candidates.Take(3).ToList();
            }

            // 4. 組成回答
            return new OutfitAssistantResponseDto
            {
                Answer = $"AI 助理忙線中，依今天體感 {temp}°C 為你挑選以下穿搭。",
                Outfits = picked
            };

        }
    }
}
