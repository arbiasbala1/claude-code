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
- A synthetic-data Claude API demo and a code-graded prompt evaluation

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

The repository root `.mcp.json` connects Claude Code to a separate, one-tool demo
server. From the repository root, install this package in the Python environment used
by Claude Code:

```powershell
python -m pip install -e .\employee-management-mcp
```

In the Claude Code session, approve the project MCP configuration if prompted, then run
`/mcp` and check for `employee-training-demo`. Ask Claude to call
`get_department_headcounts` to verify the connection. The tool returns synthetic data
and does not access the employee database.

To inspect it with the MCP Inspector CLI:

```powershell
npx --yes @modelcontextprotocol/inspector --cli python -m employee_management_mcp.mcp_demo --method tools/list
npx --yes @modelcontextprotocol/inspector --cli python -m employee_management_mcp.mcp_demo --method tools/call --tool-name get_department_headcounts
```

## Claude API demo and evaluation

Install the project as above, then set the API key and a model available to your account.
The demo does not read the employee database; it sends only the synthetic role counts in
`claude_api.py`.

```powershell
$env:ANTHROPIC_API_KEY = "your-api-key"
$env:ANTHROPIC_MODEL = "claude-sonnet-5-5"
employee-management-api-demo
```

If the installed script is not on `PATH`, run `python -m employee_management_mcp.claude_api`.

Run the small prompt evaluation with the same environment variables:

```powershell
python .\evals\run_eval.py
```

`evals\cases.json` contains eleven synthetic cases with expected department headcounts.
The code grader checks those exact fields and the runner exits unsuccessfully if the
pass rate falls below the dataset's threshold. The evaluation makes one API request per
tool call and one structured-output request per case, and does not send records from
the SQLite database.

## Test

```sh
python -m pip install pytest
python -m pytest
```
