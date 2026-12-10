from __future__ import annotations

import json
from pathlib import Path
from typing import Any

from employee_management_mcp.claude_api import summarize_department_roles
from employee_management_mcp.evaluation import grade_summary


def main() -> int:
    dataset_path = Path(__file__).with_name("cases.json")
    dataset: dict[str, Any] = json.loads(dataset_path.read_text(encoding="utf-8"))
    cases = dataset["cases"]
    minimum_pass_rate = dataset["minimum_pass_rate"]
    if not cases:
        raise ValueError("The evaluation dataset must contain at least one case")
    if (
        not isinstance(minimum_pass_rate, (int, float))
        or not 0 <= minimum_pass_rate <= 1
    ):
        raise ValueError("minimum_pass_rate must be between 0 and 1")

    passed = 0
    for case in cases:
        result = summarize_department_roles(case["role_counts"])
        is_pass, reason = grade_summary(result, case["expected_headcounts"])
        if is_pass:
            passed += 1
        print(f"{'PASS' if is_pass else 'FAIL'} {case['name']}: {reason}")

    pass_rate = passed / len(cases)
    print(
        f"Score: {passed}/{len(cases)} ({pass_rate:.0%}); "
        f"required {minimum_pass_rate:.0%}"
    )
    return 0 if pass_rate >= minimum_pass_rate else 1


if __name__ == "__main__":
    raise SystemExit(main())
