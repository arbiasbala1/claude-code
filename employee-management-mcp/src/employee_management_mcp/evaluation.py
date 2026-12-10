from __future__ import annotations

from collections.abc import Mapping

from .claude_api import DepartmentSummary


def grade_summary(
    result: DepartmentSummary,
    expected_headcounts: Mapping[str, int],
) -> tuple[bool, str]:
    if result["department_headcounts"] != dict(expected_headcounts):
        return False, "department headcounts did not match the expected values"
    if not result["summary"].strip():
        return False, "summary was empty"
    return True, "passed"
