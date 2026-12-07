from __future__ import annotations

import sqlite3
from pathlib import Path
from typing import Any


class EmployeeNotFoundError(ValueError):
    pass


class EmployeeValidationError(ValueError):
    pass


class EmployeeStore:
    def __init__(self, database_path: str | Path) -> None:
        self.database_path = str(database_path)
        self._initialize()

    def _connect(self) -> sqlite3.Connection:
        connection = sqlite3.connect(self.database_path)
        connection.row_factory = sqlite3.Row
        return connection

    def _initialize(self) -> None:
        with self._connect() as connection:
            connection.execute(
                """
                CREATE TABLE IF NOT EXISTS employees (
                    id INTEGER PRIMARY KEY AUTOINCREMENT,
                    name TEXT NOT NULL,
                    department TEXT NOT NULL,
                    title TEXT NOT NULL,
                    email TEXT NOT NULL UNIQUE
                )
                """
            )

    def get_employees(self) -> list[dict[str, Any]]:
        with self._connect() as connection:
            rows = connection.execute(
                "SELECT id, name, department, title, email FROM employees ORDER BY id"
            ).fetchall()
        return [dict(row) for row in rows]

    def get_employee_by_id(self, employee_id: int) -> dict[str, Any]:
        with self._connect() as connection:
            row = connection.execute(
                """
                SELECT id, name, department, title, email
                FROM employees
                WHERE id = ?
                """,
                (employee_id,),
            ).fetchone()

        if row is None:
            raise EmployeeNotFoundError(f"Employee {employee_id} was not found")
        return dict(row)

    def create_employee(
        self,
        name: str,
        department: str,
        title: str,
        email: str,
    ) -> dict[str, Any]:
        values = {
            "name": name.strip(),
            "department": department.strip(),
            "title": title.strip(),
            "email": email.strip().lower(),
        }

        missing = [field for field, value in values.items() if not value]
        if missing:
            raise EmployeeValidationError(
                f"Missing required fields: {', '.join(missing)}"
            )
        if "@" not in values["email"]:
            raise EmployeeValidationError("email must contain '@'")

        try:
            with self._connect() as connection:
                cursor = connection.execute(
                    """
                    INSERT INTO employees (name, department, title, email)
                    VALUES (?, ?, ?, ?)
                    """,
                    (
                        values["name"],
                        values["department"],
                        values["title"],
                        values["email"],
                    ),
                )
                employee_id = cursor.lastrowid
        except sqlite3.IntegrityError as error:
            raise EmployeeValidationError(
                "An employee with this email already exists"
            ) from error

        if employee_id is None:
            raise RuntimeError("Employee creation did not return an ID")
        return self.get_employee_by_id(employee_id)
