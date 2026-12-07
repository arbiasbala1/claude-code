# Employee Management MCP Server

A Python MCP server that demonstrates tools, a resource, and a reusable prompt for
employee management.

## Features

- `get_employees`: retrieve all employees
- `get_employee_by_id`: retrieve an employee by numeric ID
- `create_employee`: validate and create an employee
- `employee://{id}`: expose employee details as a resource
- `employee_report`: generate prompts for department summaries
- SQLite persistence

## Setup

```sh
cd employee-management-mcp
python -m pip install -e .
```

## Run

```sh
employee-management-mcp
```

The database defaults to `employees.db` beside this project. Override it with:

```sh
EMPLOYEE_DATABASE=/path/to/employees.db employee-management-mcp
```

## Test

```sh
python -m pip install pytest
python -m pytest
```
