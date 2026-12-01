---
title: Email
order: 70
description: Sending email, templates and the SMTP package.
---

The platform sends email only through `IEmailSender` (`PiranhaCommerce.Core.Email`), which has one method, `SendAsync(EmailMessage)`. Nothing in the core knows about SMTP or any provider.

Until you register a sender, mail is **not sent** and a warning is logged, without the content, which may hold a reset link. To send real mail, add a plugin or your own class:

```csharp
builder.Services.AddSingleton<IEmailSender, MySmtpSender>();   // after AddPiranhaCommerceCore(): the last registration wins
```

## An email is a key plus data, never words

`EmailMessage` is `(To, TemplateKey, Variables)`. There is no subject or body in it.

- The package that sends an email **declares** it with an `IEmailTemplateContributor`: a key, a name, and each variable with a description and a sample value. It fills in the variables.
- The **words** belong to whichever email sender is installed.
- The variable names are a public contract, because templates refer to them.

## Choosing a sender

### SMTP

`PiranhaCommerce.Email.Smtp` (with `PiranhaCommerce.Email.Smtp.Admin` for the admin section) sends through any SMTP server using MailKit, and keeps the wording itself.

**Templates.** Each email's subject, text and optional HTML are Liquid templates (through Fluid: loops and conditions, no way to run code). Edit them in **Email > Email templates** or through `/api/v1/email-templates`.

- Each starts with the shipped wording, and "reset" goes back to it.
- A template that does not parse, or cannot render with the email's sample data, is refused on save.
- HTML bodies HTML-encode every variable. Text bodies and subjects do not, and a subject is forced onto one line.
- An email with no stored or shipped wording (a third-party package's key you have not written yet) fails to send with a clear message, and the admin lists it as "not set up".

**Settings** under `PiranhaCommerce:Email:Smtp`:

| Setting | Meaning |
|---|---|
| `Host`, `Port` | The server. The port defaults to 587. |
| `Security` | `StartTls` (default), `SslOnConnect`, `Auto`, or `None` for a local mail catcher only. |
| `Username`, `Password` | Keep the password in user secrets or your host's secret store. |
| `FromAddress`, `FromName`, `ReplyToAddress` | The sender details. |
| `TimeoutSeconds` | How long to wait for the server. |

Server certificates are always validated. The recipient must be exactly one valid address, and neither the recipient nor the subject is logged.

**In development**, run a mail catcher such as smtp4dev or Papercut and set `Security` to `None`.

### Mailjet

`PiranhaCommerce.Email.Mailjet` sends each email through Mailjet's Send API (v3.1) using a **template you design in Mailjet**. The words live there, so with it installed instead of SMTP there is no template editor here. Add `MailjetEmailPlugin` in place of the SMTP plugin (and before the email outbox).

**Settings** under `PiranhaCommerce:Email:Mailjet`:

| Setting | |
|---|---|
| `ApiKey`, `SecretKey` | From your Mailjet account. Keep the secret key out of source control (an environment variable or a secret store). |
| `FromAddress`, `FromName` | The sender. Mailjet only sends from an address or domain you have validated in Mailjet. |
| `ReplyToAddress` | Optional. |
| `Templates` | Which Mailjet template each email uses: the email's key and the template's numeric id, e.g. `Templates:order.confirmation = 1234567`. **An email with no entry is not sent** (it fails at once and shows under Failed emails). |
| `Subjects` | Optional subject lines by key, in place of the template's own. Plain text only. |
| `TemplateErrorReportingAddress` | Optional. Mailjet reports a mistake in a template (a misspelt variable) to this address, and does not deliver that email. |

**Building the templates.** Every email has a key and a list of named variables (the same ones the SMTP templates use). `GET /api/v1/email/mailjet/templates` lists each email with its variables, a description and sample values, and which Mailjet template it is linked to (`null` when none). Build a template in Mailjet that uses those names, with Mailjet's template language switched on (the package always asks for it), then add its id to `Templates`. Variables are sent as JSON: text, numbers, true/false, and lists of those (an order's `lines`, for example, is a list of objects). A variable with no value is left out, so it is empty in the template. See Mailjet's template-language documentation for how to print, loop over and test variables. This package has not been tried against a live Mailjet account yet (its tests use a stand-in), so check each template with Mailjet's preview or a test order.

**Failures.** A 4xx answer other than "too many requests" (wrong key, a template Mailjet will not send, an address it refuses) is given up on at once, because trying again cannot help; fix it and use **Send again** on the Failed emails page. Too many requests, a 5xx, a timeout or no answer are tried again. The error shown is Mailjet's own code and message; the customer's data is not repeated in it.

With the sample host, set `PiranhaCommerce:Email:Provider` to `Mailjet` to use it in place of SMTP.

## What gets sent today

| Email | When | Setting |
|---|---|---|
| Password reset and sign-in links | A shopper or staff member asks for one | |
| Order confirmation (plain text) | Every order placed | `PiranhaCommerce:Ecommerce:SendOrderConfirmations`, default on |
| `order.shipped` | A parcel is sent: carrier, tracking, what is in it and what is still to come | `PiranhaCommerce:Ecommerce:SendOrderUpdates`, default on |
| `order.cancelled` | An order is cancelled; says what is still to be refunded if they paid | `SendOrderUpdates` |
| `order.refunded` | A refund is recorded: the amount and the total refunded so far, however it was booked (by hand, from the admin, or by the provider's webhook) | `SendOrderUpdates` |

Order update emails go out after the change is saved. Marking an order completed by hand sends no shipped email, because there is no parcel or tracking to tell them. Crediting a gift voucher on cancel is not announced as a refund.

Staff and shoppers also get email for returns, disputes, low stock, review replies, back-in-stock requests, email verification and unreconciled payments; each is described on the page of the feature that sends it.

Each email is a template in Email > Email templates (SMTP) with its variables listed there. The variable names are the contract for other senders, including Mailjet (see its API list above).

## Failures and speed

A failing mail server never fails the request that triggered it: the order is still placed, and the failure is logged.

Without the outbox below, the email is sent before the checkout response returns, so a slow provider slows checkout, and an email that fails is lost.

### The email outbox

`PiranhaCommerce.Email.Outbox` stores each email in the database and sends it in the background. Callers still use `IEmailSender`; the outbox takes over whichever sender is registered when you add it, so **add its plugin after your email plugin**:

```csharp
.AddPlugin<SmtpEmailAdminPlugin>()
.AddPlugin<EmailOutboxPlugin>()           // or EmailOutboxAdminPlugin, which adds this and the Failed emails page
```

Then add a migration in your host (it creates `email.EmailOutbox`). What it does:

- A request that sends email only stores a row, so a slow or broken mail server no longer slows or affects checkout.
- A failed send is tried again after 1 minute, 5 minutes, 15 minutes, 1 hour and 3 hours, then given up on and marked failed. A sender that throws `EmailNotDeliverableException` (not set up, no template for the key, not a valid address) is given up on at once.
- Delivery is at least once: if the host stops between sending and recording it, the email goes again.
- A stored email can hold a password-reset link, so its data is emptied as soon as it is sent. A failed email keeps its data for 3 days so it can be sent again; after that the data is emptied too. Finished rows are deleted after 14 days.
- A sign-in or reset link that arrives late may already have expired.
- If the sender is not set up (or no sender is installed) nothing is stored, and callers see the same failure as before.
- Several hosts can run it at once; each email is taken by one of them.

Settings under `PiranhaCommerce:Email:Outbox`: `PollSeconds` (default 10; 0 turns the background sender off, and mail waits), `MaxAttempts` (5), `RetentionDays` (14) and `FailedDataDays` (3).

**Failed emails.** `PiranhaCommerce.Email.Outbox.Admin` adds Email > Failed emails, which lists failed emails (and those still waiting) with the address, which email it was and what went wrong, and a **Send again** button that gives it a fresh set of tries. It also has **Delete**. Once a failed email's data has been removed it cannot be sent again: ask for the email again. The same is in the API under `/api/v1/email/outbox` (`GET`, `POST {id}/send-again`, `DELETE {id}`), for staff with the *Change shop settings* permission, because the list shows customers' addresses. It never returns the data of an email.

Where a reset or verification email is requested through the API, a result of "sent" now means "stored for sending".
