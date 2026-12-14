import unittest

import agent_quality_metrics as m


def pull(number=1, branch="feat/x", created="2026-12-01T10:00:00Z", review_comments=0):
    return {"number": number, "title": "feat(x): y", "head": {"ref": branch}, "created_at": created,
            "merged_at": None, "review_comments": review_comments}


def run(run_id, conclusion, created, branch="feat/x", name=m.VERIFY_WORKFLOW):
    return {"id": run_id, "name": name, "conclusion": conclusion, "created_at": created, "head_branch": branch}


class AgentQualityMetricsTests(unittest.TestCase):
    def test_bot_pull_requests_are_not_agent_work(self):
        self.assertFalse(m.is_agent_pull_request(pull(branch="dependabot/nuget/x")))
        self.assertTrue(m.is_agent_pull_request(pull(branch="feat/x")))

    def test_runs_are_matched_by_branch_and_time(self):
        runs = [run(1, "success", "2026-11-30T10:00:00Z"), run(2, "success", "2026-12-01T11:00:00Z"),
                run(3, "success", "2026-12-01T11:00:00Z", branch="other")]
        self.assertEqual([2], [r["id"] for r in m.pull_request_runs(pull(), runs)])

    def test_first_pass_and_failed_steps(self):
        runs = [run(1, "failure", "2026-12-01T11:00:00Z"), run(2, "success", "2026-12-01T12:00:00Z")]
        row = m.summarize(pull(), [{}, {}], [], runs, {1: ["Unit and integration tests"]})
        self.assertFalse(row["first_pass"])
        self.assertEqual(1, row["followup_commits"])
        self.assertEqual(["Unit and integration tests"], row["failed_steps"])

    def test_outside_cause_is_not_an_agent_mistake(self):
        runs = [run(1, "failure", "2026-12-01T11:00:00Z")]
        row = m.summarize(pull(), [{}], [], runs, {1: ["Check NuGet packages for known vulnerabilities"]})
        self.assertTrue(row["first_fail_external"])
        self.assertEqual([], row["failed_steps"])
        self.assertEqual(1, row["external_failures"])

    def test_review_corrections_count_changes_requested_and_comments(self):
        row = m.summarize(pull(review_comments=2), [{}], [{"state": "CHANGES_REQUESTED"}, {"state": "APPROVED"}], [], {})
        self.assertEqual(3, row["review_corrections"])
        self.assertFalse(row["has_ci"])

    def test_repeated_step_needs_two_pull_requests(self):
        rows = []
        for number in (1, 2):
            runs = [run(number, "failure", "2026-12-01T11:00:00Z", branch=f"b{number}")]
            rows.append(m.summarize(pull(number, f"b{number}"), [{}], [], runs, {number: ["Unit and integration tests"]}))
        self.assertEqual([("Unit and integration tests", 2)], m.aggregate(rows)["repeated"])
        self.assertIn("Unit and integration tests", m.render_markdown(rows, "2026-12-01"))


if __name__ == "__main__":
    unittest.main()
