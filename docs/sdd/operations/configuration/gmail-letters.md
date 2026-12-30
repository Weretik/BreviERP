# Gmail letters «Листування» (MAIL-001)

Managers' work Gmail is read into the client and lead cards. Reading uses the Google client that already [sends КП](crm-gmail.md), with a separate consent: `openid`, `email` and `https://www.googleapis.com/auth/gmail.readonly`. It cannot send, change or delete anything. A mailbox is connected only by its owner, signed in to their own Brevi account.

## Configuration

| Key | Where | Value |
| --- | --- | --- |
| `Correspondence:Gmail:ClientId`, `Correspondence:Gmail:ClientSecret` | Secret Manager `crm-gmail-client-id`, `crm-gmail-client-secret` → `Correspondence__Gmail__ClientId`, `Correspondence__Gmail__ClientSecret` | the same Web client as for КП |
| `Correspondence:Gmail:RedirectUri` | default in code | `https://api.brevi.com.ua/api/correspondence/mailbox/google-callback` |
| `Correspondence:Gmail:ReturnPage` | default in code | `https://office.brevi.com.ua/crm/unsorted-letters` |
| `Correspondence:Gmail:LettersPerMinute`, `Correspondence:Gmail:RetryWaitSeconds` | default in code | 90 and 20 |

The deploy workflow (`Choose Gmail reading secrets` in `.github/workflows/deploy-cloudrun.yml`) attaches the two secrets to the API and to the `brevierp-tasks` job while `CRM_GMAIL_ENABLED` is `'true'`. Without them «Підключити пошту» answers «Читання пошти ще не налаштовано на сервері» and the task does nothing.

## One-time setup in Google Cloud (owner)

Project **BreviERP Mail** (`brevierp-mail`), <https://console.cloud.google.com/auth/overview?project=brevierp-mail>:

1. **Data Access → Add or remove scopes**: add `https://www.googleapis.com/auth/gmail.readonly`, Update, Save.
2. **Clients → «BreviERP — надсилання КП» → Authorized redirect URIs → Add URI**: `https://api.brevi.com.ua/api/correspondence/mailbox/google-callback`, Save. The old address stays.
3. **Audience** stays External, In production. The scope is a restricted one: without verification Google shows «Google hasn't verified this app» and allows up to 100 people.

## Connect a mailbox (its owner)

1. Sign in to the admin with your own account → «Нерозібрані листи» → «Підключити пошту».
2. Pick the work Gmail. On «Google hasn't verified this app» press Advanced → Go to …, then tick the permission to read mail and press Continue.
3. The page returns with the address. The first letters appear within 15 minutes; two years of history take from minutes to a few hours, by the number of letters (90 a minute).

## Check and failures

- «Нерозібрані листи» shows only a problem: not connected, the access to Gmail is lost (password changed or access revoked in the Google account), or the last error.
- «Фонові задачі» → «Листування Gmail»: the last run and its text.
- The page returns with `gmail=error&reason=google`: the permission box was not ticked or Google refused; connect again.
- «Gmail API вимкнено в проєкті Google»: enable Gmail API in `brevierp-mail`.
- `redirect_uri_mismatch` on Google's page: step 2 of the setup is missing.

## Switch off

«Відключити» in «Нерозібрані листи» forgets the token of one mailbox; its letters stay. The owner of the Google account can also remove Brevi in their Google security settings; that stops sending КП from it too. Turning off the task «Листування Gmail» stops reading for everyone.

## Local development

Add `http://localhost:5000/api/correspondence/mailbox/google-callback` to your own Web client and set the four keys in user secrets. Without them reading stays off locally.
