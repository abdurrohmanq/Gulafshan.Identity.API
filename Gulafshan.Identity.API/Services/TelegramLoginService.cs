using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Gulafshan.Identity.API.Services;

// Temporary single-instance verification store. Neither Telegram's deep-link token nor
// a phone number alone can complete a browser session.
internal sealed class TelegramLoginService(IConfiguration config)
{
    private sealed class Challenge(string phone, string browser, string link)
    {
        public string Phone { get; } = phone;
        public string Browser { get; } = browser;
        public string Link { get; } = link;
        public DateTimeOffset Expires { get; } = DateTimeOffset.UtcNow.AddMinutes(5);
        public long? TelegramUser { get; set; }
        public bool Verified { get; set; }
    }
    private readonly object gate = new();
    private readonly Dictionary<string, Challenge> sessions = [];
    private readonly Dictionary<string, Challenge> links = [];
    private readonly Dictionary<long, Challenge> chats = [];
    public string? BotToken => config["Telegram:BotToken"];
    public string? BotUsername => config["Telegram:BotUsername"]?.Trim().TrimStart('@');
    public bool Ready => !string.IsNullOrWhiteSpace(BotToken) && Regex.IsMatch(BotUsername ?? "", "^[A-Za-z0-9_]{5,32}$");

    public (string Session, string Link)? Start(string? phone)
    {
        if (!Ready || phone is null || !Regex.IsMatch(phone, @"^\+998\d{9}$")) return null;
        lock (gate)
        {
            Cleanup();
            if (sessions.Count >= 10000) return null;
            var session = Convert.ToHexString(RandomNumberGenerator.GetBytes(32)).ToLowerInvariant();
            var link = Convert.ToHexString(RandomNumberGenerator.GetBytes(24)).ToLowerInvariant();
            var challenge = new Challenge(phone, session, link);
            sessions.Add(session, challenge); links.Add(link, challenge);
            return (session, $"https://t.me/{BotUsername}?start={link}");
        }
    }

    public bool Bind(string link, long user)
    {
        lock (gate)
        {
            Cleanup();
            if (!links.Remove(link, out var c) || c.Verified) return false;
            c.TelegramUser = user; chats[user] = c; return true;
        }
    }
    public bool Verify(long user, long contactUser, string? phone)
    {
        lock (gate)
        {
            Cleanup();
            if (user != contactUser || !chats.TryGetValue(user, out var c) || c.TelegramUser != user) return false;
            var digits = new string((phone ?? "").Where(char.IsAsciiDigit).ToArray());
            if ("+" + digits != c.Phone) return false;
            c.Verified = true; chats.Remove(user); return true;
        }
    }
    public (string Status, string? Phone) Consume(string? session)
    {
        lock (gate)
        {
            Cleanup();
            if (session is null || !sessions.TryGetValue(session, out var c)) return ("expired", null);
            if (!c.Verified) return ("pending", null);
            sessions.Remove(session); links.Remove(c.Link); return ("verified", c.Phone);
        }
    }
    private void Cleanup()
    {
        var now = DateTimeOffset.UtcNow;
        foreach (var key in sessions.Where(x => x.Value.Expires <= now).Select(x => x.Key).ToArray()) sessions.Remove(key);
        foreach (var key in links.Where(x => x.Value.Expires <= now).Select(x => x.Key).ToArray()) links.Remove(key);
        foreach (var key in chats.Where(x => x.Value.Expires <= now).Select(x => x.Key).ToArray()) chats.Remove(key);
    }
}

// Long polling keeps local development possible without a publicly reachable webhook.
// Only one Identity instance may poll a given bot token.
internal sealed class TelegramLoginWorker(TelegramLoginService login, ILogger<TelegramLoginWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!login.Ready) { logger.LogWarning("Telegram login is not configured"); return; }
        using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(40) };
        var baseUrl = $"https://api.telegram.org/bot{login.BotToken}/";
        long offset = 0;
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var response = await client.PostAsJsonAsync(baseUrl + "getUpdates", new { offset, timeout = 25, allowed_updates = new[] { "message" } }, stoppingToken);
                if (!response.IsSuccessStatusCode)
                {
                    logger.LogWarning("Telegram getUpdates returned HTTP {StatusCode}. Check the bot token and whether another polling client or webhook is active", (int)response.StatusCode);
                    await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
                    continue;
                }
                using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync(stoppingToken));
                if (!body.RootElement.GetProperty("ok").GetBoolean()) throw new InvalidOperationException();
                foreach (var update in body.RootElement.GetProperty("result").EnumerateArray())
                {
                    offset = update.GetProperty("update_id").GetInt64() + 1;
                    if (!update.TryGetProperty("message", out var msg) || !msg.TryGetProperty("from", out var from) || !msg.TryGetProperty("chat", out var chat) || !chat.TryGetProperty("type", out var type) || type.GetString() != "private") continue;
                    var user = from.GetProperty("id").GetInt64();
                    if (chat.GetProperty("id").GetInt64() != user) continue;
                    if (msg.TryGetProperty("text", out var text) && text.GetString() is string value && value.StartsWith("/start ", StringComparison.Ordinal))
                    {
                        var ok = login.Bind(value[7..].Trim(), user);
                        await Send(client, baseUrl, user, ok ? "Telefon raqamingizni tasdiqlash uchun quyidagi tugmani bosing." : "Havola eskirgan. Saytdan qaytadan urinib ko'ring.", ok, stoppingToken);
                    }
                    else if (msg.TryGetProperty("text", out var plainText) && plainText.GetString() == "/start")
                    {
                        await Send(client, baseUrl, user, "Assalomu alaykum! Kirish uchun avval Gulafshan saytida telefon raqamingizni kiriting va Telegram botni sayt orqali oching.", false, stoppingToken);
                    }
                    else if (msg.TryGetProperty("contact", out var contact))
                    {
                        var ok = contact.TryGetProperty("user_id", out var id) && login.Verify(user, id.GetInt64(), contact.GetProperty("phone_number").GetString());
                        await Send(client, baseUrl, user, ok ? "Raqamingiz tasdiqlandi. Saytga qayting." : "Raqam mos kelmadi. Saytda kiritgan raqamingiz Telegram hisobingiz raqami bilan bir xil bo'lishi kerak.", !ok, stoppingToken);
                    }
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception) { logger.LogWarning("Telegram login polling failed; retrying"); await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken); }
        }
    }
    private static async Task Send(HttpClient client, string url, long chat, string text, bool contact, CancellationToken ct)
    {
        object keyboard = contact ? new { keyboard = new[] { new[] { new { text = "Telefon raqamni ulashish", request_contact = true } } }, resize_keyboard = true, one_time_keyboard = true } : new { remove_keyboard = true };
        using var response = await client.PostAsJsonAsync(url + "sendMessage", new { chat_id = chat, text, reply_markup = keyboard }, ct);
        response.EnsureSuccessStatusCode();
    }
}
