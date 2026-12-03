# ICG.NetCore.Utilities.Email.Resend ![](https://img.shields.io/github/license/iowacomputergurus/netcore.utilities.email.Resend.svg)

![Build Status](https://github.com/IowaComputerGurus/netcore.utilities.email.resend/actions/workflows/ci-build.yml/badge.svg)

![](https://img.shields.io/nuget/v/icg.netcore.utilities.email.resend.svg) ![](https://img.shields.io/nuget/dt/icg.netcore.utilities.email.resend.svg)

This library provides an easy-to-use implementation of Resend-based email delivery.  This abstraction with proper interfaces allows email implementation inside of your project with little effort and easy-to-manage integration, and boasts features such as automatic environment name appending as well as robust email templates.

This package depends on the ICG.NetCore.Utilities.Email project for template implementation

## Dependencies
The following additional NuGet packages are installed with this extension.

* [Resend](https://www.nuget.org/packages/resend/) - For email delivery
* [ICG NET Core Utilities Email](https://github.com/IowaComputerGurus/netcore.utilities.email) - For Email Template Configuration

### Resend Account
You must have a [Resend Account](https://www.resend.com) and an API key value to utilize this service.

## Usage

### Installation
Standard installation via HuGet Package Manager
``` powershell
Install-Package ICG.NetCore.Utilities.Email.Resend
```

### Setup & Configuration Options
To setup the needed dependency injection items for this library, add the following line in your DI setup.
``` csharp
services.UseIcgNetCoreUtilitiesEmailResend();
```

Additionally, you must specify the needed configuration elements within your AppSettings.json file

``` json
  "ResendServiceOptions": {
    "AdminEmail": "test@test.com",
    "AdminName": "John Smith",
    "ResendApiKey": "YourKey",
    "AlwaysTemplateEmails": true,
    "AddEnvironmentSuffix": true
  },
  "EmailTemplateSettings": {
    "DefaultTemplatePath": "Template.html",
    "AdditionalTemplates": { "SpecialTemplate": "File.html" }
  }
```


| Setting | Description |
| --- | --- |
| AdminEmail | This is the email address used as the "from" address and also for any usage of the "SendToAdministrator" option |
| AdminName | If specified this is the name that will be used for the "From" address on all outbound emails |
| ResendApiKey | The API Key to use for default sending of email addresses |
| AlwaysTemplateEmails | If selected ALL emails sent will be templated, by default using the "DefaultTemplate" as configured |
| AddEnvironmentSuffix | If selected, all outbound emails sent from non-production addresses will have the environment name added to the end of the subject |
| DefaultTemplatePath | The path, relative to the application root, where the default HTML template can be found for emails |
| AdditionalTemplates | These are name/value pairs of additional templates and totally optional |


### Usage

Usage is primarily completed by injecting the IEmailService interface into your respective project, and one injected email can be sent with a single line of code. 

``` csharp
_ResendService.SendEmail("recipient@me.com", "My Subject", "<p>Hello!</p>");
```
Inline documentation exists for all API methods. We will continue to add more to this documentation in the future (PR's Welcome)

## Running Without Secrets (Local Development, CI & AI Agents)

This provider supports the shared `EmailDeliveryOptions` delivery modes from [ICG.NetCore.Utilities.Email](https://github.com/IowaComputerGurus/netcore.utilities.email#delivery-modes-secret-free-development-testing--ai-agents).

* **Outside Production, simply leave `ResendServiceOptions:ResendApiKey` unset** – messages are automatically captured to `.email-outbox/` (JSON metadata, rendered HTML and the Resend-native payload) instead of being sent, and a warning is logged.
* Or choose a mode explicitly:

```json
{
  "EmailDeliveryOptions": {
    "Mode": "Capture"
  }
}
```

| Mode | Behavior |
| --- | --- |
| `Live` (default) | Sent via Resend |
| `Capture` | Written to the outbox only – no secrets needed |
| `CaptureAndLive` | Written to the outbox and sent |
| `Redirect` | Sent, but all recipients replaced with `EmailDeliveryOptions:RedirectTo` |

The `NetCore.Utilities.Email.Resend.IntegrationTest` console app defaults to `Capture`, so contributors can run it without an API key.

**Production safety:** automatic capture never happens in Production, and any non-`Live` mode makes the application fail at startup in Production unless `EmailDeliveryOptions:AllowNonLiveModeInProduction` is `true`.

## Related Projects

ICG has a number of other related projects as well

* [AspNetCore.Utilities](https://www.github.com/iowacomputergurus/aspnetcore.utilities)
* [NetCore.Utilities.Email.Smtp](https://www.github.com/iowacomputergurus/netcore.utilities.Email.Smtp)
* [NetCore.Utilities.Email.SendGrid](https://www.github.com/iowacomputergurus/netcore.utilities.Email.SendGrid)
* [NetCore.Utilities.Spreadsheet](https://www.github.com/iowacomputergurus/netcore.utilities.spreadsheet)
* [NetCore.Utilities.UnitTesting](https://www.github.com/iowacomputergurus/netcore.utilities.unittesting)
