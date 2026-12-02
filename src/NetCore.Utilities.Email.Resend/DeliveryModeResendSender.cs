using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Resend;

namespace ICG.NetCore.Utilities.Email.Resend;

/// <summary>
///     An <see cref="IResendSender" /> that honors <see cref="EmailDeliveryOptions" />, capturing and/or redirecting
///     messages before handing them to the live <see cref="ResendSender" />.
/// </summary>
public class DeliveryModeResendSender : IResendSender
{
    private readonly Func<IResendSender> _liveSenderFactory;
    private readonly IOptions<ResendServiceOptions> _resendOptions;
    private readonly IOptions<EmailDeliveryOptions> _deliveryOptions;
    private readonly IEmailDeliveryModeResolver _modeResolver;
    private readonly IEmailOutbox _outbox;
    private readonly IHostEnvironment _hostEnvironment;
    private readonly ILogger<DeliveryModeResendSender> _logger;

    /// <summary>
    ///     Creates the sender
    /// </summary>
    /// <param name="liveSenderFactory">
    ///     Creates the sender used for live delivery, normally <see cref="ResendSender" />. Only invoked when a message is
    ///     actually delivered, so the Resend client is never created in <see cref="EmailDeliveryMode.Capture" /> mode.
    /// </param>
    /// <param name="resendOptions">Resend options, used to determine if the provider is configured</param>
    /// <param name="deliveryOptions">Delivery options</param>
    /// <param name="modeResolver">Resolves the effective delivery mode</param>
    /// <param name="outbox">Where captured messages are stored</param>
    /// <param name="hostEnvironment">The host environment (optional)</param>
    /// <param name="logger">Logger (optional)</param>
    public DeliveryModeResendSender(Func<IResendSender> liveSenderFactory, IOptions<ResendServiceOptions> resendOptions,
        IOptions<EmailDeliveryOptions> deliveryOptions, IEmailDeliveryModeResolver modeResolver, IEmailOutbox outbox,
        IHostEnvironment hostEnvironment = null, ILogger<DeliveryModeResendSender> logger = null)
    {
        _liveSenderFactory = liveSenderFactory;
        _resendOptions = resendOptions;
        _deliveryOptions = deliveryOptions;
        _modeResolver = modeResolver;
        _outbox = outbox;
        _hostEnvironment = hostEnvironment;
        _logger = logger ?? NullLogger<DeliveryModeResendSender>.Instance;
    }

    /// <inheritdoc />
    public async Task<bool> SendMessage(EmailMessage message)
    {
        var configured = !string.IsNullOrWhiteSpace(_resendOptions.Value?.ResendApiKey);
        var mode = _modeResolver.Resolve(ResendMessageCaptureConverter.ProviderName, configured);

        switch (mode)
        {
            case EmailDeliveryMode.Capture:
                await CaptureAsync(message, mode, false);
                return true;
            case EmailDeliveryMode.CaptureAndLive:
                await CaptureAsync(message, mode, true);
                return await SendLiveAsync(message, configured);
            case EmailDeliveryMode.Redirect:
                Redirect(message);
                return await SendLiveAsync(message, configured);
            default:
                return await SendLiveAsync(message, configured);
        }
    }

    private Task<bool> SendLiveAsync(EmailMessage message, bool configured)
    {
        if (!configured)
            throw new InvalidOperationException(
                "Resend API key is not configured (ResendServiceOptions:ResendApiKey). " +
                "For local development, CI or AI agents set EmailDeliveryOptions:Mode to 'Capture' to run without secrets.");
        return _liveSenderFactory().SendMessage(message);
    }

    private async Task CaptureAsync(EmailMessage message, EmailDeliveryMode mode, bool sentLive)
    {
        var captured = ResendMessageCaptureConverter.ToCapturedEmail(message);
        captured.DeliveryMode = mode;
        captured.SentLive = sentLive;
        captured.EnvironmentName = _hostEnvironment?.EnvironmentName;
        await _outbox.SaveAsync(captured);
        _logger.LogWarning("Captured email {EmailId} '{Subject}' to {To} ({Mode}); see the email outbox",
            captured.Id, captured.Subject, string.Join(", ", captured.To.Select(t => t.Email)), mode);
    }

    private void Redirect(EmailMessage message)
    {
        var redirectTo = _deliveryOptions.Value.RedirectTo;
        message.Subject = EmailRedirectHelper.BuildRedirectedSubject(message.Subject,
            message.To?.Select(a => a.Email), message.Cc?.Select(a => a.Email), message.Bcc?.Select(a => a.Email));
        message.To = new EmailAddressList { redirectTo };
        message.Cc = null;
        message.Bcc = null;
        _logger.LogWarning("Redirecting email '{Subject}' to {RedirectTo}", message.Subject, redirectTo);
    }
}
