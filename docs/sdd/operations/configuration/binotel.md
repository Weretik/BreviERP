# Binotel calls (TEL-001)

«Дзвінки» in the client card come from Binotel, the client's own telephony. Brevi cannot get the access itself: the API key and secret belong to the Binotel account of Brevi (the client), and only its owner or Binotel support can issue them and set the webhook address. Until they are set the module is off: the tab says Binotel is not connected, the task does nothing, the webhook answers 404, and the deploy works as before.

## Configuration

| Key | Where | Value |
| --- | --- | --- |
| `Binotel:Key` | Secret Manager `binotel-key` → `Binotel__Key` | API key from the Binotel cabinet |
| `Binotel:Secret` | Secret Manager `binotel-secret` → `Binotel__Secret` | API secret from the Binotel cabinet |
| `Binotel:WebhookToken` | Secret Manager `binotel-webhook-token` → `Binotel__WebhookToken` | a random string of 32+ letters and digits that Brevi makes; it is the last part of the webhook address |
| `Binotel:CompanyId` | environment, optional | Binotel company id; calls of another company are refused |
| `Binotel:AllowedIps` | environment, optional | comma-separated addresses Binotel posts from (ask Binotel support); empty allows any address, the token still applies |
| `Binotel:RequestsPerMinute`, `Binotel:TooFrequentWaitSeconds` | environment, optional | 60 and 30 by default |

The deploy workflow (`Find Binotel secrets` in `.github/workflows/deploy-cloudrun.yml`) attaches each secret only when it exists, to the API and to the `brevierp-tasks` job. The Cloud Run runtime service account already has Secret Accessor on the project.

## Steps to connect

1. **Client (Binotel account owner).** Check that the tariff includes the API (Binotel names it «API» or «Інтеграція з CRM»); if not, ask the Binotel manager to turn it on. In the Binotel cabinet open the API settings (or write to Binotel support) and get the **key** and the **secret**. Send them to the owner privately, not in a shared chat.
2. **Owner.** Make the webhook token: any random string of 32+ letters and digits (for example from a password generator).
3. **Owner.** Google Cloud Console → project `brevistoreapi` → Security → Secret Manager → Create secret, three times: `binotel-key`, `binotel-secret`, `binotel-webhook-token` with those values.
4. **Owner.** GitHub → `pnevman-creator/brevi-api` → Sync fork. The deploy attaches the secrets (its log says «Binotel secret … found: attaching it»).
5. **Client or Binotel support.** Set the «API CALL COMPLETED» webhook to `https://api.brevi.com.ua/api/telephony/binotel/webhook/<token>` (the token of step 2). Binotel support usually does this on request.
6. **Owner, in the admin.** «Фонові задачі» → «Дзвінки Binotel» → turn on (every hour). Each run loads up to 25 minutes of history backward in 24-hour windows and continues next hour until 180 empty days in a row; «Запустити зараз» speeds it up.
7. **Owner, in the admin.** «Адміністрування → Телефонія Binotel»: tie each internal number to its manager. Numbers seen in calls without a manager are listed there.

## Check

- «Телефонія Binotel» shows a problem only: missing key and secret, missing webhook token, or the last error of the task (for example «невірний ключ або секрет API»).
- A test call to Brevi appears in the client card within a minute when the client's contact has that phone (matched by the last 9 digits).
- «Слухати» asks Binotel for a fresh link each time; the links expire, so they are never stored.

## Switch off

Delete the three secrets (or one of them) and Sync fork again: without key and secret the task and «Слухати» stop, without the token the webhook answers 404. The saved calls stay.
