# AGENTS.md

Guidance for AI coding agents working **in this repository** and in applications that **use** `ICG.NetCore.Utilities.Email.Resend`.

## Using this provider in an application (no secrets needed)

- Never ask for, or commit, a Resend secret to make email work locally or in tests.
- Register as usual: `services.UseIcgNetCoreUtilitiesEmailResend(configuration);`
- Outside Production, leave `ResendServiceOptions:ResendApiKey` unset: every email is **captured** to `.email-outbox/` instead of being sent, and a warning is logged. Or set the mode explicitly:
  ```json
  { "EmailDeliveryOptions": { "Mode": "Capture" } }
  ```
- Captured files: `*.json` (metadata), `*.html` (rendered body) and `*.payload.json` (Resend-native payload). The newest files have the largest timestamp prefix.
- To verify an email was sent, use one of these from [ICG.NetCore.Utilities.Email](https://github.com/IowaComputerGurus/netcore.utilities.email#ai-agents-mcp-server-icg-email-outbox):
  - **MCP server** `icg-email-outbox` (`dnx ICG.NetCore.Utilities.Email.OutboxMcp --yes`): `clear_outbox`, trigger the feature, then `list_emails` / `get_email latest`.
  - **HTTP** (when the app calls `app.MapIcgEmailOutbox()` from `ICG.NetCore.Utilities.Email.AspNetCore`): `GET /_dev/emails/api/emails`.
  - **Tests**: `services.UseIcgEmailCapture()` + `outbox.ShouldHaveSentAsync(...)` from `ICG.NetCore.Utilities.Email.Testing`.
- Never set `EmailDeliveryOptions:AllowNonLiveModeInProduction` to make something work. Any non-`Live` mode in Production is meant to fail at startup.
- The Resend client is created lazily, so capture mode never needs a client or key.

## Working on this repository

- Solution: `src/NetCore.Utilities.Email.Resend.sln`. Run commands from `src/`.
- Build: `dotnet build NetCore.Utilities.Email.Resend.sln`. Test: `dotnet test NetCore.Utilities.Email.Resend.sln`. Tests need no Resend credentials.
- Package versions are managed centrally in `Directory.Packages.props` (repository root). Add `<PackageReference Include="..." />` without a version, and add the version there.
- Projects:
  - `NetCore.Utilities.Email.Resend` – the provider. `DeliveryModeResendSender` wraps the low-level sender and asks `IEmailDeliveryModeResolver` (core package) whether to send, capture or redirect. `ResendMessageCaptureConverter` turns the native message into a `CapturedEmail`.
  - `NetCore.Utilities.Email.Resend.Tests` – xUnit tests
  - `NetCore.Utilities.Email.Resend.IntegrationTest` – console app that sends sample messages; it defaults to `Capture` mode, so it runs with no key
- Delivery modes, the outbox and production safety rules live in the core repository, [netcore.utilities.email](https://github.com/IowaComputerGurus/netcore.utilities.email). Change behavior there, not here.
- Pull request descriptions start with `* fixes #<issue>` for each issue resolved.
