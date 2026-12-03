using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Resend;

namespace ICG.NetCore.Utilities.Email.Resend;

/// <summary>
///     Converts a Resend <see cref="EmailMessage" /> into a provider-neutral <see cref="CapturedEmail" />
/// </summary>
public static class ResendMessageCaptureConverter
{
    /// <summary>
    ///     The provider name recorded on captured messages
    /// </summary>
    public const string ProviderName = "Resend";

    /// <summary>
    ///     Creates a <see cref="CapturedEmail" /> from the message, including the Resend JSON payload as raw content
    /// </summary>
    public static CapturedEmail ToCapturedEmail(EmailMessage message)
    {
        var captured = new CapturedEmail
        {
            Provider = ProviderName,
            From = ToAddress(message.From),
            ReplyTo = ToAddress(message.ReplyTo?.FirstOrDefault()),
            Subject = message.Subject,
            HtmlBody = message.HtmlBody,
            TextBody = message.TextBody,
            RawContent = JsonSerializer.Serialize(message),
            RawContentType = "application/json"
        };
        captured.To.AddRange(ToAddresses(message.To));
        captured.Cc.AddRange(ToAddresses(message.Cc));
        captured.Bcc.AddRange(ToAddresses(message.Bcc));

        foreach (var attachment in message.Attachments ?? new List<EmailAttachment>())
        {
            var content = attachment.Content.HasValue ? attachment.Content.Value.AsByteArray() : Array.Empty<byte>();
            captured.Attachments.Add(
                CapturedEmailAttachment.FromContent(attachment.Filename, attachment.ContentType, content));
        }

        return captured;
    }

    private static IEnumerable<CapturedEmailAddress> ToAddresses(EmailAddressList list) =>
        list == null ? Enumerable.Empty<CapturedEmailAddress>() : list.Select(ToAddress);

    private static CapturedEmailAddress ToAddress(EmailAddress address) =>
        address == null ? null : new CapturedEmailAddress(address.Email, address.DisplayName);
}
