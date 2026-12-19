# Nova Poshta statuses (SHP-001)

The client card tab «Відправки» keeps delivery addresses and Nova Poshta waybills without any setup. Statuses («В дорозі», «У відділенні», «Отримано») need the Nova Poshta API key of Brevi's own Nova Poshta account: Brevi only reads statuses with it and creates nothing. Until the key is set «Оновити статус» answers «Нову пошту не підключено», the task «Статуси Нової пошти» does nothing, and the deploy works as before.

## Configuration

| Key | Where | Value |
| --- | --- | --- |
| `NovaPoshta:ApiKey` | Secret Manager `nova-poshta-api-key` → `NovaPoshta__ApiKey` | the API key from the Nova Poshta business cabinet |
| `NovaPoshta:BaseUrl` | environment, optional | `https://api.novaposhta.ua/v2.0/json/` by default |

The deploy workflow (`Find Nova Poshta secret` in `.github/workflows/deploy-cloudrun.yml`) attaches the secret only when it exists, to the API and to the `brevierp-tasks` job. The Cloud Run runtime service account already has Secret Accessor on the project.

## Steps to connect

1. **Client (owner of the Nova Poshta account).** Nova Poshta business cabinet (new.novaposhta.ua) → «Налаштування» → «Безпека» → create or copy the API key. Send it to the owner privately, not in a shared chat or the correction sheet.
2. **Owner.** Google Cloud Console → project `brevistoreapi` → Security → Secret Manager → Create secret `nova-poshta-api-key` with that value.
3. **Owner.** GitHub → `pnevman-creator/brevi-api` → Sync fork. The deploy attaches the secret (its log says «Nova Poshta secret nova-poshta-api-key found: attaching it»).
4. **Client, in the admin.** «Фонові задачі» → «Статуси Нової пошти» → turn on (every hour). «Запустити зараз» checks at once.

## Check

- «Адміністрування → Нова пошта» shows a problem only: no key, or the last error of the task (for example «Нова пошта повернула помилку: API key expired»).
- «Оновити статус» on a recent waybill shows Nova Poshta's status and the planned delivery day.

## Switch off

Delete the secret and Sync fork again: «Оновити статус» answers 503 and the task does nothing. Addresses, waybills and the last known statuses stay.
