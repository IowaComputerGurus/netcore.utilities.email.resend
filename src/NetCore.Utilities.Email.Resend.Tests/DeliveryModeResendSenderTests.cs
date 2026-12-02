using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Moq;
using Resend;
using Xunit;

namespace ICG.NetCore.Utilities.Email.Resend.Tests;

public class DeliveryModeResendSenderTests
{
    private readonly Mock<IResendSender> _live = new();
    private readonly InMemoryEmailOutbox _outbox = new();
    private int _liveCreated;

    private DeliveryModeResendSender Create(EmailDeliveryOptions delivery, string apiKey = "key",
        string environment = "Development")
    {
        var env = new Mock<IHostEnvironment>();
        env.Setup(e => e.EnvironmentName).Returns(environment);
        var options = Options.Create(delivery);
        _live.Setup(l => l.SendMessage(It.IsAny<EmailMessage>())).ReturnsAsync(true);
        return new DeliveryModeResendSender(() =>
            {
                _liveCreated++;
                return _live.Object;
            }, Options.Create(new ResendServiceOptions { ResendApiKey = apiKey }), options,
            new EmailDeliveryModeResolver(options, env.Object), _outbox, env.Object);
    }

    private static EmailMessage Message()
    {
        var message = new EmailMessage
        {
            From = new EmailAddress { Email = "from@test.com", DisplayName = "Sender" },
            Subject = "Welcome",
            HtmlBody = "<p>Hello</p>",
            TextBody = "Hello"
        };
        message.To.Add("to@test.com");
        message.Cc = new EmailAddressList { "cc@test.com" };
        message.Attachments = [new EmailAttachment { Filename = "file.txt", Content = new byte[] { 1, 2, 3 } }];
        return message;
    }

    [Fact]
    public async Task Live_ShouldSend()
    {
        var message = Message();

        Assert.True(await Create(new EmailDeliveryOptions()).SendMessage(message));

        _live.Verify(l => l.SendMessage(message), Times.Once);
        Assert.Empty(await _outbox.ListAsync());
    }

    [Fact]
    public async Task Capture_ShouldCaptureMessage_WithoutCreatingResendClient()
    {
        Assert.True(await Create(new EmailDeliveryOptions { Mode = EmailDeliveryMode.Capture }).SendMessage(Message()));

        Assert.Equal(0, _liveCreated);
        var captured = Assert.Single(await _outbox.ListAsync());
        Assert.Equal("Resend", captured.Provider);
        Assert.Equal("from@test.com", captured.From.Email);
        Assert.Equal("Sender", captured.From.Name);
        Assert.Equal("to@test.com", captured.To.Single().Email);
        Assert.Equal("cc@test.com", captured.Cc.Single().Email);
        Assert.Equal("Welcome", captured.Subject);
        Assert.Equal("<p>Hello</p>", captured.HtmlBody);
        Assert.Equal("Hello", captured.TextBody);
        Assert.Equal(3, Assert.Single(captured.Attachments).SizeBytes);
        Assert.Equal("application/json", captured.RawContentType);
        Assert.Contains("\"subject\":\"Welcome\"", captured.RawContent);
    }

    [Fact]
    public async Task MissingApiKey_ShouldAutoCapture_OutsideProduction()
    {
        Assert.True(await Create(new EmailDeliveryOptions(), apiKey: null).SendMessage(Message()));

        Assert.Equal(0, _liveCreated);
        Assert.Single(await _outbox.ListAsync());
    }

    [Fact]
    public async Task MissingApiKey_InProduction_ShouldThrowClearError()
    {
        var sender = Create(new EmailDeliveryOptions(), apiKey: null, environment: "Production");

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => sender.SendMessage(Message()));

        Assert.Contains("EmailDeliveryOptions:Mode", ex.Message);
    }

    [Fact]
    public async Task Capture_InProduction_ShouldThrow()
    {
        var sender = Create(new EmailDeliveryOptions { Mode = EmailDeliveryMode.Capture }, environment: "Production");

        await Assert.ThrowsAsync<InvalidOperationException>(() => sender.SendMessage(Message()));
        Assert.Equal(0, _liveCreated);
    }

    [Fact]
    public async Task CaptureAndLive_ShouldCaptureAndSend()
    {
        var message = Message();

        await Create(new EmailDeliveryOptions { Mode = EmailDeliveryMode.CaptureAndLive }).SendMessage(message);

        _live.Verify(l => l.SendMessage(message), Times.Once);
        Assert.True(Assert.Single(await _outbox.ListAsync()).SentLive);
    }

    [Fact]
    public async Task Redirect_ShouldReplaceRecipients_AndSend()
    {
        var message = Message();

        await Create(new EmailDeliveryOptions { Mode = EmailDeliveryMode.Redirect, RedirectTo = "qa@test.com" })
            .SendMessage(message);

        _live.Verify(l => l.SendMessage(message), Times.Once);
        Assert.Equal("qa@test.com", Assert.Single(message.To).Email);
        Assert.Null(message.Cc);
        Assert.Equal("[Redirected | To: to@test.com | Cc: cc@test.com] Welcome", message.Subject);
    }
}
