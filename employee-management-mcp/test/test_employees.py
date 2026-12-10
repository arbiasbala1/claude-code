from pathlib import Path

import pytest

from employee_management_mcp.employees import (
    EmployeeNotFoundError,
    EmployeeValidationError,
    EmployeeStore,
)
from employee_management_mcp.mcp_demo import get_department_headcounts


@pytest.fixture()
def store(tmp_path: Path) -> EmployeeStore:
    return EmployeeStore(tmp_path / "employees.db")


def test_create_and_retrieve_employee(store: EmployeeStore) -> None:
    employee = store.create_employee(
        "Ana Smith",
        "Engineering",
        "Software Engineer",
        "ana@example.com",
    )

    assert employee["id"] == 1
    assert employee["name"] == "Ana Smith"
    assert store.get_employee_by_id(1) == employee
    assert store.get_employees() == [employee]


def test_missing_employee(store: EmployeeStore) -> None:
    with pytest.raises(EmployeeNotFoundError, match="Employee 5 was not found"):
        store.get_employee_by_id(5)


def test_create_employee_validates_required_fields(store: EmployeeStore) -> None:
    with pytest.raises(EmployeeValidationError, match="Missing required fields"):
        store.create_employee("", "Engineering", "Developer", "ana@example.com")


def test_create_employee_validates_email(store: EmployeeStore) -> None:
    with pytest.raises(EmployeeValidationError, match="email must contain"):
        store.create_employee("Ana", "Engineering", "Developer", "invalid")


def test_create_employee_rejects_duplicate_email(store: EmployeeStore) -> None:
    store.create_employee("Ana", "Engineering", "Developer", "ana@example.com")

    with pytest.raises(EmployeeValidationError, match="email already exists"):
        store.create_employee("Other Ana", "Finance", "Analyst", "ana@example.com")


def test_training_mcp_tool_returns_synthetic_department_headcounts() -> None:
    assert get_department_headcounts() == {
        "Engineering": 3,
        "Finance": 1,
    }
