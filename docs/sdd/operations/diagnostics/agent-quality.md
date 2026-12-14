# Agent pull request quality

How the repository measures whether agent-written pull requests pass its own guards, and how repeated mistakes become rules. No model is called; every number comes from GitHub history.

## What is measured

| Metric | Meaning |
| --- | --- |
| First-pass CI | The first run of the `verify` job (build, maps, OpenAPI, architecture rules, tests) on the pull request passed. |
| Failed runs and failed steps | How many CI runs of the pull request failed and which step failed in each. |
| Outside causes | A failure from a new NuGet security advisory is counted separately: it is not the agent's mistake. |
| Follow-up commits | Commits after the first commit of the pull request. |
| Review corrections | Reviews that requested changes plus review comments. The owner mostly reviews in chat, so this number is close to zero and is not a reliable signal yet. |

Pull requests from `dependabot/*` and `renovate/*` are excluded; every other pull request counts as agent-assisted.

## How it runs

- Script: `tools/ci/agent_quality_metrics.py` (tests in `tools/ci/test_agent_quality_metrics.py`). Locally: `python3 tools/ci/agent_quality_metrics.py --repo Weretik/BreviERP --since 2026-12-01`.
- Workflow: `.github/workflows/agent-quality-report.yml` runs every Monday and on demand. It writes the report of the last 7 days to the job summary and uploads the report and the per-PR data as an artifact. It changes no branch, so it never triggers a deploy.
- Baseline: [the report of all history up to 2026-12-14](agent-quality-baseline-2026-12-14.md).

## Limits of the numbers

- The CI step `Unit and integration tests` runs several test projects at once, so a failure there does not say whether an architecture test or a unit test failed. Splitting the step would sharpen the report.
- The oldest pull requests (October) have no run of the current workflow, so their first-pass rate is not available.

## Agent error log

The loop is: guard, measure, result. When the same step fails in two or more pull requests (the "Repeated mistakes" table of the weekly report), add a rule to `AGENTS.md` or a test that catches it earlier, record it here, and read the next weekly reports to see whether the failure disappeared.

| Date | Repeated failure | Pull requests | Guard added | Result in later reports |
| --- | --- | ---: | --- | --- |
| 2026-12-14 | Unit and integration tests fail on the first run | 34 of 259 | None yet. First decide whether to split the CI step so architecture tests report separately. | To be filled from the next weekly reports. |
| 2026-12-14 | `HostApiTests` fail | 7 | None yet. | To be filled. |
