from __future__ import annotations

import json
import os
from collections.abc import Mapping
from typing import TypedDict

from anthropic import Anthropic


class DepartmentSummary(TypedDict):
    department_headcounts: dict[str, int]
    summary: str


SYSTEM_PROMPT = (
    "Use get_synthetic_role_counts to retrieve the employee role counts before "
    "answering. Calculate each department's headcount by adding its role counts. "
    "Return only a JSON object with department_headcounts (department names "
    "mapped to integer totals) and summary (a concise factual sentence). Do not "
    "invent details."
)

ROLE_COUNTS_TOOL = {
    "name": "get_synthetic_role_counts",
    "description": "Retrieve the synthetic department role counts for this demo.",
    "input_schema": {"type": "object", "properties": {}, "required": []},
}

SUMMARY_SCHEMA = {
    "type": "object",
    "properties": {
        "department_headcounts": {
            "type": "object",
            "additionalProperties": {"type": "integer"},
        },
        "summary": {"type": "string"},
    },
    "required": ["department_headcounts", "summary"],
    "additionalProperties": False,
}


def _parse_summary(response_text: str) -> DepartmentSummary:
    try:
        result = json.loads(response_text)
    except json.JSONDecodeError as error:
        raise ValueError("Claude response was not valid JSON") from error

    if not isinstance(result, dict):
        raise ValueError("Claude response must be a JSON object")

    headcounts = result.get("department_headcounts")
    summary = result.get("summary")
    if not isinstance(headcounts, dict) or not all(
        isinstance(name, str) and type(count) is int
        for name, count in headcounts.items()
    ):
        raise ValueError("department_headcounts must map names to integer totals")
    if not isinstance(summary, str) or not summary.strip():
        raise ValueError("summary must be a non-empty string")

    return {"department_headcounts": headcounts, "summary": summary}


def summarize_department_roles(
    role_counts: Mapping[str, Mapping[str, int]],
) -> DepartmentSummary:
    model = os.environ.get("ANTHROPIC_MODEL", "").strip()
    if not model:
        raise RuntimeError("Set ANTHROPIC_MODEL to a model available to your API key")

    client = Anthropic()
    response = client.messages.create(
        model=model,
        max_tokens=300,
        system=SYSTEM_PROMPT,
        tools=[ROLE_COUNTS_TOOL],
        tool_choice={"type": "tool", "name": ROLE_COUNTS_TOOL["name"]},
        messages=[
            {
                "role": "user",
                "content": "Summarize the department headcounts.",
            }
        ],
    )

    tool_uses = [block for block in response.content if block.type == "tool_use"]
    if len(tool_uses) != 1 or tool_uses[0].name != ROLE_COUNTS_TOOL["name"]:
        raise ValueError("Claude did not make the expected role-count tool call")

    tool_result = json.dumps(
        {
            department: dict(counts)
            for department, counts in role_counts.items()
        },
        sort_keys=True,
    )
    response = client.messages.create(
        model=model,
        max_tokens=300,
        system=SYSTEM_PROMPT,
        output_config={
            "format": {
                "type": "json_schema",
                "schema": SUMMARY_SCHEMA,
            }
        },
        messages=[
            {
                "role": "user",
                "content": "Summarize the department headcounts.",
            },
            {"role": "assistant", "content": response.content},
            {
                "role": "user",
                "content": [
                    {
                        "type": "tool_result",
                        "tool_use_id": tool_uses[0].id,
                        "content": tool_result,
                    }
                ],
            },
        ],
    )
    response_text = next(
        (block.text for block in response.content if block.type == "text"),
        None,
    )
    if response_text is None:
        raise ValueError("Claude response did not contain a text block")
    return _parse_summary(response_text)


def main() -> None:
    synthetic_role_counts = {
        "Engineering": {"Developer": 2, "Designer": 1},
        "Finance": {"Analyst": 1},
    }
    summary = summarize_department_roles(synthetic_role_counts)
    print(json.dumps(summary, indent=2))


if __name__ == "__main__":
    main()
