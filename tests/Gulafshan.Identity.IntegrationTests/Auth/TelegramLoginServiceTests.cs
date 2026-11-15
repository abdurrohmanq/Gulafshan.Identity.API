using Gulafshan.Identity.API.Services;
using Microsoft.Extensions.Configuration;

namespace Gulafshan.Identity.IntegrationTests.Auth;

public sealed class TelegramLoginServiceTests
{
    private static TelegramLoginService Create() => new(new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
    {
        ["Telegram:BotUsername"] = "gulafshanbot", ["Telegram:BotToken"] = "test-token"
    }).Build());

    [Fact]
    public void RequiresOwnMatchingContactAndConsumesSessionOnce()
    {
        var service = Create();
        var challenge = service.Start("+998905710460")!.Value;
        var linkToken = new Uri(challenge.Link).Query.Split('=')[1];
        Assert.NotEqual(challenge.Session, linkToken);
        Assert.Equal("pending", service.Consume(challenge.Session).Status);
        Assert.True(service.Bind(linkToken, 42));
        Assert.False(service.Bind(linkToken, 43));
        Assert.False(service.Verify(42, 43, "+998905710460"));
        Assert.False(service.Verify(42, 42, "+998901111111"));
        Assert.True(service.Verify(42, 42, "998905710460"));
        Assert.Equal(("verified", "+998905710460"), service.Consume(challenge.Session));
        Assert.Equal("expired", service.Consume(challenge.Session).Status);
    }

    [Fact]
    public void RejectsInvalidPhoneOrMissingConfiguration()
    {
        Assert.Null(Create().Start("+998123"));
        Assert.Null(new TelegramLoginService(new ConfigurationBuilder().Build()).Start("+998905710460"));
    }
}
