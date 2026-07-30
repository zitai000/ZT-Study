#!/usr/bin/env python3
import argparse
from pathlib import Path


DEPENDENTS = {
    "system_map": {"page_inventory", "screen_breakdown", "screen_logic", "data_design", "generation_plan", "implementation_sync", "qa_test_cases"},
    "page_inventory": {"screen_breakdown", "screen_logic", "generation_plan", "implementation_sync", "qa_test_cases"},
    "screen_breakdown": {"screen_logic", "generation_plan", "implementation_sync", "qa_test_cases"},
    "screen_logic": {"generation_plan", "implementation_sync", "qa_test_cases"},
    "data_design": {"screen_logic", "generation_plan", "implementation_sync", "qa_test_cases"},
    "generation_plan": {"implementation_sync", "qa_test_cases"},
    "implementation_sync": {"qa_test_cases"},
}


def frontmatter(text: str) -> dict[str, str]:
    if not text.startswith("---"):
        return {}
    end = text.find("\n---", 3)
    if end < 0:
        return {}
    result = {}
    for line in text[3:end].splitlines():
        if ":" in line and not line.startswith(" "):
            key, value = line.split(":", 1)
            result[key.strip()] = value.strip()
    return result


def artifact(path: Path) -> str:
    return frontmatter(path.read_text(encoding="utf-8-sig")).get("artifact", "")


def system_root(path: Path, root: Path) -> Path:
    parts = path.relative_to(root).parts
    if len(parts) >= 3 and parts[0] == "systems":
        return root / "systems" / parts[1]
    return root


def mark(path: Path, reason: str) -> bool:
    text = path.read_text(encoding="utf-8-sig")
    if "\nstatus: stale" in text:
        return False
    changed = False
    for status in ["draft", "reviewing", "approved", "generated", "synced"]:
        token = f"\nstatus: {status}"
        if token in text:
            text = text.replace(token, "\nstatus: stale", 1)
            changed = True
            break
    if not changed:
        return False
    if "\n## Stale Reason\n" not in text:
        text = text.rstrip() + f"\n\n## Stale Reason\n\n{reason}\n"
    path.write_text(text, encoding="utf-8")
    return True


def main() -> int:
    parser = argparse.ArgumentParser()
    parser.add_argument("root", help="SystemWorkshop root")
    parser.add_argument("--changed", required=True, help="Changed file relative to root")
    parser.add_argument("--reason", default="上游产物发生变化。")
    args = parser.parse_args()

    root = Path(args.root)
    changed = root / args.changed
    if not changed.exists():
        print(f"Changed file not found: {changed}")
        return 1

    targets = DEPENDENTS.get(artifact(changed), set())
    touched = 0
    for path in system_root(changed, root).rglob("*.md"):
        if path != changed and artifact(path) in targets and mark(path, args.reason):
            touched += 1
            print(f"stale: {path.relative_to(root)}")
    print(f"Marked {touched} files stale")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
