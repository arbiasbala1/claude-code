import json
from types import SimpleNamespace

import pytest

from employee_management_mcp import claude_api


def test_summarize_department_roles_uses_messages_api(monkeypatch: pytest.MonkeyPatch) -> None:
    calls: list[dict[str, object]] = []

    class FakeMessages:
        def create(self, **kwargs: object) -> SimpleNamespace:
            calls.append(kwargs)
            if len(calls) == 1:
                return SimpleNamespace(
                    content=[
                        SimpleNamespace(
                            type="tool_use",
                            name="get_synthetic_role_counts",
                            id="tool-1",
                        )
                    ]
                )
            return SimpleNamespace(
                content=[
                    SimpleNamespace(
                        type="text",
                        text=json.dumps(
                            {
                                "department_headcounts": {"Engineering": 3},
                                "summary": "Engineering has three team members.",
                            }
                        ),
                    )
                ]
            )

    monkeypatch.setenv("ANTHROPIC_MODEL", "test-model")
    monkeypatch.setattr(
        claude_api,
        "Anthropic",
        lambda: SimpleNamespace(messages=FakeMessages()),
    )

    result = claude_api.summarize_department_roles(
        {"Engineering": {"Developer": 2, "Designer": 1}}
    )

    assert result["department_headcounts"] == {"Engineering": 3}
    assert len(calls) == 2
    assert calls[0]["model"] == "test-model"
    assert calls[0]["max_tokens"] == 300
    assert calls[0]["tools"] == [claude_api.ROLE_COUNTS_TOOL]
    assert calls[1]["output_config"]["format"]["type"] == "json_schema"
    assert calls[1]["messages"][2]["content"][0]["type"] == "tool_result"


def test_summarize_department_roles_requires_model(
    monkeypatch: pytest.MonkeyPatch,
) -> None:
    monkeypatch.delenv("ANTHROPIC_MODEL", raising=False)

    with pytest.raises(RuntimeError, match="Set ANTHROPIC_MODEL"):
        claude_api.summarize_department_roles({})


def test_summarize_department_roles_rejects_invalid_json(
    monkeypatch: pytest.MonkeyPatch,
) -> None:
    class FakeMessages:
        calls = 0

        def create(self, **kwargs: object) -> SimpleNamespace:
            self.calls += 1
            assert kwargs["model"] == "test-model"
            if self.calls == 1:
                return SimpleNamespace(
                    content=[
                        SimpleNamespace(
                            type="tool_use",
                            name="get_synthetic_role_counts",
                            id="tool-1",
                        )
                    ]
                )
            return SimpleNamespace(
                content=[SimpleNamespace(type="text", text="not JSON")]
            )

    monkeypatch.setenv("ANTHROPIC_MODEL", "test-model")
    monkeypatch.setattr(
        claude_api,
        "Anthropic",
        lambda: SimpleNamespace(messages=FakeMessages()),
    )

    with pytest.raises(ValueError, match="not valid JSON"):
        claude_api.summarize_department_roles({})


def test_summarize_department_roles_requires_expected_tool_call(
    monkeypatch: pytest.MonkeyPatch,
) -> None:
    class FakeMessages:
        def create(self, **kwargs: object) -> SimpleNamespace:
            assert kwargs["tool_choice"] == {
                "type": "tool",
                "name": "get_synthetic_role_counts",
            }
            return SimpleNamespace(content=[])

    monkeypatch.setenv("ANTHROPIC_MODEL", "test-model")
    monkeypatch.setattr(
        claude_api,
        "Anthropic",
        lambda: SimpleNamespace(messages=FakeMessages()),
    )

    with pytest.raises(ValueError, match="expected role-count tool call"):
        claude_api.summarize_department_roles({})
