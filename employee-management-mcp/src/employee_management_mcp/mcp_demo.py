from __future__ import annotations

from mcp.server.fastmcp import FastMCP


mcp = FastMCP("Employee Training Demo")


@mcp.tool()
def get_department_headcounts() -> dict[str, int]:
    """Return synthetic department headcounts for the MCP training demo."""
    return {
        "Engineering": 3,
        "Finance": 1,
    }


def main() -> None:
    mcp.run()


if __name__ == "__main__":
    main()
