import json
from pathlib import Path

from employee_management_mcp.evaluation import grade_summary


def test_eval_dataset_has_at_least_ten_cases_with_correct_headcounts() -> None:
    dataset_path = Path(__file__).parents[1] / "evals" / "cases.json"
    dataset = json.loads(dataset_path.read_text(encoding="utf-8"))
    cases = dataset["cases"]

    assert len(cases) >= 10
    for case in cases:
        expected = {
            department: sum(role_counts.values())
            for department, role_counts in case["role_counts"].items()
        }
        assert case["expected_headcounts"] == expected


def test_grade_summary_requires_exact_headcounts() -> None:
    result = {
        "department_headcounts": {"Engineering": 3},
        "summary": "Engineering has three team members.",
    }

    assert grade_summary(result, {"Engineering": 3}) == (True, "passed")
    assert grade_summary(result, {"Engineering": 2}) == (
        False,
        "department headcounts did not match the expected values",
    )
