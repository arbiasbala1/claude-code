from __future__ import annotations

import json
import os
from pathlib import Path

from mcp.server.fastmcp import FastMCP

from .employees import (
    EmployeeNotFoundError,
    EmployeeValidationError,
    EmployeeStore,
)


database_path = os.environ.get(
    "EMPLOYEE_DATABASE",
    str(Path(__file__).resolve().parents[2] / "employees.db"),
)
store = EmployeeStore(database_path)
mcp = FastMCP("Employee Management")


@mcp.tool()
def get_employees() -> list[dict]:
    """Retrieve all employees."""
    return store.get_employees()


@mcp.tool()
def get_employee_by_id(employee_id: int) -> dict:
    """Retrieve one employee by its numeric ID."""
    try:
        return store.get_employee_by_id(employee_id)
    except EmployeeNotFoundError as error:
        return {"error": str(error)}



@mcp.tool()
def create_employee(
    name: str,
    department: str,
    title: str,
    email: str,
) -> dict:
    """Create a new employee."""
    try:
        return store.create_employee(name, department, title, email)
    except EmployeeValidationError as error:
        return {"error": str(error)}



@mcp.resource("employee://{employee_id}")
def employee_resource(employee_id: str) -> str:
    """Expose employee details as a MCP resource."""
    try:
        employee = store.get_employee_by_id(int(employee_id))
    except (EmployeeNotFoundError, ValueError) as error:
        return json.dumps({"error": str(error)})
    return json.dumps(employee)


@mcp.prompt()
def employee_report(employee_ids: str = "") -> str:
    """Create a reusable prompt for summarizing employee records."""
    if employee_ids.strip():
        return (
            "Summarize these employees by department and role. "
            f"Use employee IDs: {employee_ids}. "
            "Call get_employee_by_id for each ID and report missing employees clearly."
        )

    return (
        "Retrieve all employees, summarize them by department, and identify "
        "department headcount, common roles, and notable gaps."
    )


def main() -> None:
    mcp.run()


if __name__ == "__main__":
    main()



