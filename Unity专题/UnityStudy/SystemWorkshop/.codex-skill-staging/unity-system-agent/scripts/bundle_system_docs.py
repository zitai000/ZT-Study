#!/usr/bin/env python3
import argparse
from datetime import datetime
from pathlib import Path


ORDER = ["00_规则", "01_功能", "02_界面", "03_数据", "04_生成", "05_实现同步", "06_QA"]


def strip_frontmatter(text: str) -> str:
    if not text.startswith("---"):
        return text.strip()
    end = text.find("\n---", 3)
    return text[end + 4:].strip() if end >= 0 else text.strip()


def collect(system_root: Path, output: Path) -> list[Path]:
    result = []
    for folder in ORDER:
        root = system_root / folder
        if root.exists():
            result.extend(sorted(path for path in root.rglob("*.md") if path.resolve() != output.resolve()))
    return result


def main() -> int:
    parser = argparse.ArgumentParser()
    parser.add_argument("root", help="SystemWorkshop root")
    parser.add_argument("system", help="System name")
    parser.add_argument("--output", help="Optional output file")
    args = parser.parse_args()

    root = Path(args.root).resolve()
    system_root = root / "systems" / args.system
    if not system_root.exists():
        print(f"System directory not found: {system_root}")
        return 1

    output = Path(args.output).resolve() if args.output else system_root / "99_归档" / f"{args.system}.系统工坊归档.md"
    sources = collect(system_root, output)
    if not sources:
        print(f"No source Markdown found: {system_root}")
        return 1

    lines = [
        "---",
        "artifact: final_upload_package",
        f"system: {args.system}",
        "status: draft",
        f"generated_at: {datetime.now().strftime('%Y-%m-%d %H:%M:%S')}",
        f"source_count: {len(sources)}",
        "---",
        "",
        f"# {args.system} 系统工坊归档",
        "",
        "## 来源清单",
        "",
    ]
    for path in sources:
        lines.append(f"- `{path.relative_to(root).as_posix()}`")

    lines.extend(["", "## 系统最终口径", ""])
    for path in sources:
        lines.extend([
            f"### {path.stem}",
            "",
            f"> source: `{path.relative_to(root).as_posix()}`",
            "",
            strip_frontmatter(path.read_text(encoding="utf-8-sig")),
            "",
        ])

    lines.extend(["## 实现同步结论", "", "以归档中实现同步和 QA 章节为准。", ""])
    output.parent.mkdir(parents=True, exist_ok=True)
    output.write_text("\n".join(lines), encoding="utf-8")
    print(output)
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
