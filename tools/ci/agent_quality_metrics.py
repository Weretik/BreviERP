#!/usr/bin/env python3
"""Measure how well agent-written pull requests pass the repository's own guards.

Reads pull requests, their commits, reviews and CI runs from GitHub through the `gh` CLI and prints a
Markdown report (and optionally JSON). No model is called; everything comes from GitHub history.

Per pull request it records: whether the first CI run of the `verify` workflow passed, how many CI
attempts failed, which steps failed (architecture tests, structure, OpenAPI, maps, unit tests), how many
follow-up commits came after the first one, and how many corrections were asked in review.

Usage:
    python3 tools/ci/agent_quality_metrics.py --repo Weretik/BreviERP [--since 2026-11-01] \
        [--markdown report.md] [--json report.json]
"""
from __future__ import annotations

import argparse
import json
import subprocess
import sys
from collections import Counter, defaultdict
from concurrent.futures import ThreadPoolExecutor
from datetime import datetime, timezone

# The workflow whose `verify` job runs build, architecture rules, maps, OpenAPI and tests.
VERIFY_WORKFLOW = "Deploy to Cloud Run"
# Branch prefixes that are not agent work.
BOT_PREFIXES = ("dependabot/", "renovate/")
# Steps that fail because the outside world changed (a new security advisory), not because of the agent's change.
EXTERNAL_STEPS = ("known vulnerabilities",)
# A step that fails twice or more across pull requests is a repeated agent mistake.
REPEAT_THRESHOLD = 2


def parse_time(value: str) -> datetime:
    return datetime.fromisoformat(value.replace("Z", "+00:00"))


def iso_week(value: str) -> str:
    year, week, _ = parse_time(value).isocalendar()
    return f"{year}-W{week:02d}"


def is_agent_pull_request(pull: dict) -> bool:
    """Bot pull requests are excluded; every other pull request is agent-assisted here."""
    return not pull["head"]["ref"].startswith(BOT_PREFIXES)


def is_external(step: str) -> bool:
    return any(marker in step for marker in EXTERNAL_STEPS)


def pull_request_runs(pull: dict, runs: list[dict]) -> list[dict]:
    """CI runs of one pull request: same branch, started after it was opened, oldest first."""
    opened = parse_time(pull["created_at"])
    found = [
        r for r in runs
        if r["head_branch"] == pull["head"]["ref"] and parse_time(r["created_at"]) >= opened
    ]
    return sorted(found, key=lambda r: r["created_at"])


def summarize(pull: dict, commits: list[dict], reviews: list[dict], runs: list[dict],
              failed_steps_by_run: dict[int, list[str]]) -> dict:
    verify_runs = [r for r in runs if r["name"] == VERIFY_WORKFLOW and r["conclusion"] in ("success", "failure")]
    failed_runs = [r for r in runs if r["conclusion"] == "failure"]
    steps: list[str] = []
    for run in failed_runs:
        steps.extend(failed_steps_by_run.get(run["id"], [run["name"]]))
    first_steps = failed_steps_by_run.get(verify_runs[0]["id"], [VERIFY_WORKFLOW]) if verify_runs and verify_runs[0]["conclusion"] == "failure" else []
    own_steps = [s for s in steps if not is_external(s)]
    corrections = sum(1 for r in reviews if r.get("state") == "CHANGES_REQUESTED") + pull.get("review_comments", 0)
    return {
        "number": pull["number"],
        "title": pull["title"],
        "branch": pull["head"]["ref"],
        "week": iso_week(pull["created_at"]),
        "merged": bool(pull.get("merged_at")),
        "commits": len(commits),
        "followup_commits": max(len(commits) - 1, 0),
        "has_ci": bool(verify_runs),
        "first_pass": bool(verify_runs) and verify_runs[0]["conclusion"] == "success",
        # First run failed only because of an outside cause (for example a new NuGet advisory).
        "first_fail_external": bool(first_steps) and all(is_external(s) for s in first_steps),
        "failed_runs": len(failed_runs),
        "failed_steps": own_steps,
        "external_failures": len(steps) - len(own_steps),
        "review_corrections": corrections,
    }


def rate(part: int, whole: int) -> str:
    return "n/a" if whole == 0 else f"{100 * part / whole:.0f}%"


def aggregate(rows: list[dict]) -> dict:
    with_ci = [r for r in rows if r["has_ci"]]
    steps = Counter()
    prs_per_step: dict[str, set[int]] = defaultdict(set)
    for row in rows:
        for step in row["failed_steps"]:
            steps[step] += 1
            prs_per_step[step].add(row["number"])
    repeated = sorted(
        ((step, len(prs)) for step, prs in prs_per_step.items() if len(prs) >= REPEAT_THRESHOLD),
        key=lambda item: -item[1],
    )
    weeks: dict[str, list[dict]] = defaultdict(list)
    for row in rows:
        weeks[row["week"]].append(row)
    return {
        "prs": len(rows),
        "with_ci": len(with_ci),
        "first_pass": sum(r["first_pass"] for r in with_ci),
        "first_pass_own": sum(r["first_pass"] or r["first_fail_external"] for r in with_ci),
        "external_failures": sum(r["external_failures"] for r in rows),
        "failed_runs": sum(r["failed_runs"] for r in rows),
        "followup_commits": sum(r["followup_commits"] for r in rows),
        "review_corrections": sum(r["review_corrections"] for r in rows),
        "steps": steps.most_common(),
        "repeated": repeated,
        "weeks": {week: weeks[week] for week in sorted(weeks)},
    }


def render_markdown(rows: list[dict], generated: str) -> str:
    agg = aggregate(rows)
    out = [
        "# Agent pull request quality",
        "",
        f"Generated {generated} from GitHub history. First pass means the `verify` job of the first CI run passed.",
        "",
        "## Summary",
        "",
        f"- Pull requests measured: {agg['prs']} ({agg['with_ci']} with a CI run)",
        f"- Passed CI on the first run: {agg['first_pass']} of {agg['with_ci']} ({rate(agg['first_pass'], agg['with_ci'])})",
        f"- Passed on the first run, not counting outside causes: {agg['first_pass_own']} of {agg['with_ci']} ({rate(agg['first_pass_own'], agg['with_ci'])})",
        f"- Failures from outside causes (new NuGet security advisories), not counted below: {agg['external_failures']}",
        f"- Failed CI runs in total: {agg['failed_runs']}",
        f"- Follow-up commits after the first commit: {agg['followup_commits']}",
        f"- Review corrections (changes requested and review comments): {agg['review_corrections']}",
        "",
        "## By week",
        "",
        "| Week | PRs | First-pass CI (own causes) | Failed runs | Follow-up commits | Review corrections |",
        "| --- | ---: | ---: | ---: | ---: | ---: |",
    ]
    for week, items in agg["weeks"].items():
        ci = [r for r in items if r["has_ci"]]
        out.append(
            f"| {week} | {len(items)} | {rate(sum(r['first_pass'] or r['first_fail_external'] for r in ci), len(ci))} "
            f"| {sum(r['failed_runs'] for r in items)} | {sum(r['followup_commits'] for r in items)} "
            f"| {sum(r['review_corrections'] for r in items)} |"
        )
    out += ["", "## Failing checks", ""]
    if agg["steps"]:
        out += ["| Failed step | Failures |", "| --- | ---: |"]
        out += [f"| {step} | {count} |" for step, count in agg["steps"]]
    else:
        out.append("No failed checks in this period.")
    out += ["", "## Repeated mistakes", ""]
    if agg["repeated"]:
        out.append(f"Steps that failed in {REPEAT_THRESHOLD} or more pull requests. Each is a candidate for a new rule in `AGENTS.md` or a test (see the agent error log).")
        out += ["", "| Failed step | Pull requests |", "| --- | ---: |"]
        out += [f"| {step} | {count} |" for step, count in agg["repeated"]]
    else:
        out.append("None.")
    out += ["", "## Pull requests that needed fixes", ""]
    needing = [r for r in rows if r["failed_steps"] or r["review_corrections"]]
    if needing:
        out += ["| PR | Failed runs | Failed steps | Review corrections |", "| --- | ---: | --- | ---: |"]
        for row in sorted(needing, key=lambda r: -r["number"]):
            steps = ", ".join(sorted(set(row["failed_steps"]))) or "-"
            out.append(f"| #{row['number']} {row['title'][:60]} | {row['failed_runs']} | {steps} | {row['review_corrections']} |")
    else:
        out.append("None.")
    return "\n".join(out) + "\n"


def gh_api(path: str, params: str = "") -> object:
    url = f"{path}?{params}" if params else path
    result = subprocess.run(["gh", "api", url], capture_output=True, text=True, check=False)
    if result.returncode != 0:
        raise RuntimeError(f"gh api {url} failed: {result.stderr.strip()}")
    return json.loads(result.stdout)


def paged(path: str, params: str, key: str | None = None, stop=None) -> list[dict]:
    items: list[dict] = []
    page = 1
    while True:
        data = gh_api(path, f"{params}&per_page=100&page={page}")
        chunk = data[key] if key else data
        items.extend(chunk)
        if len(chunk) < 100 or (stop and stop(chunk)):
            return items
        page += 1


def collect(repo: str, since: datetime | None) -> list[dict]:
    def old(chunk: list[dict]) -> bool:
        return since is not None and parse_time(chunk[-1]["created_at"]) < since

    pulls = paged(f"repos/{repo}/pulls", "state=all&sort=created&direction=desc", stop=old)
    pulls = [p for p in pulls if is_agent_pull_request(p) and (since is None or parse_time(p["created_at"]) >= since)]
    runs = paged(f"repos/{repo}/actions/runs", "event=pull_request", key="workflow_runs", stop=old)

    failed_steps: dict[int, list[str]] = {}
    for run in runs:
        if run["conclusion"] == "failure":
            jobs = gh_api(f"repos/{repo}/actions/runs/{run['id']}/jobs")["jobs"]
            names = [s["name"] for j in jobs for s in j["steps"] if s["conclusion"] == "failure"]
            failed_steps[run["id"]] = names or [run["name"]]

    def one(pull: dict) -> dict:
        number = pull["number"]
        detail = gh_api(f"repos/{repo}/pulls/{number}")
        commits = paged(f"repos/{repo}/pulls/{number}/commits", "")
        reviews = paged(f"repos/{repo}/pulls/{number}/reviews", "")
        return summarize(detail, commits, reviews, pull_request_runs(pull, runs), failed_steps)

    with ThreadPoolExecutor(max_workers=8) as pool:
        return sorted(pool.map(one, pulls), key=lambda r: r["number"])


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("--repo", required=True)
    parser.add_argument("--since", help="only pull requests opened on or after this date (YYYY-MM-DD)")
    parser.add_argument("--markdown", help="write the Markdown report here (default: stdout)")
    parser.add_argument("--json", help="write the per-PR data here")
    args = parser.parse_args()
    since = datetime.fromisoformat(args.since).replace(tzinfo=timezone.utc) if args.since else None
    rows = collect(args.repo, since)
    report = render_markdown(rows, datetime.now(timezone.utc).strftime("%Y-%m-%d"))
    if args.markdown:
        with open(args.markdown, "w", encoding="utf-8") as handle:
            handle.write(report)
    else:
        sys.stdout.write(report)
    if args.json:
        with open(args.json, "w", encoding="utf-8") as handle:
            json.dump(rows, handle, indent=2, ensure_ascii=False)
    return 0


if __name__ == "__main__":
    sys.exit(main())
