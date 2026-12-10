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
- A synthetic-data Claude API tool-use demo and a code-graded prompt evaluation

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

## One-tool MCP training demo

The repository root `.mcp.json` connects Claude Code to a separate one-tool server
through `scripts/run-employee-training-mcp.ps1`. Install this project into the Python
environment that the launcher selects, open Claude Code from the repository root,
approve the project MCP configuration if prompted, then use `/mcp` to check for
`employee-training-demo`. Ask Claude to call `get_department_headcounts`.

To inspect the one-tool server with the MCP Inspector CLI:

```powershell
npx --yes @modelcontextprotocol/inspector --cli python -m employee_management_mcp.mcp_demo --method tools/list
npx --yes @modelcontextprotocol/inspector --cli python -m employee_management_mcp.mcp_demo --method tools/call --tool-name get_department_headcounts
```

This tool returns synthetic data and does not access the employee database.

## Claude API demo and evaluation

Install the project, then set the API key and a model available to your account.
The API demo uses synthetic role counts only:

```powershell
$env:ANTHROPIC_API_KEY = "your-api-key"
$env:ANTHROPIC_MODEL = "claude-sonnet-5-5"
employee-management-api-demo
```

If the installed script is not on `PATH`, run:

```powershell
python -m employee_management_mcp.claude_api
```

Run the evaluation with the same environment variables:

```powershell
python .\evals\run_eval.py
```

The dataset contains eleven synthetic cases, expected department headcounts, and a
75% pass threshold. Each case makes one tool-use request and one structured-output
request. No SQLite employee records are sent to the API.

## Test

```sh
python -m pip install pytest
python -m pytest
```
