#!/usr/bin/env python3
import argparse
import re
from pathlib import Path


REQUIRED = {
    "system_map": ["## 功能目标", "## 系统范围", "## 功能点清单", "## 主流程", "## 状态机", "## needs_input"],
    "page_inventory": ["## 功能覆盖关系", "## 当前拆分队列"],
    "screen_breakdown": ["## 界面职责", "## 布局区域", "## Panel", "## Item", "## State", "## 动态 Prefab"],
    "screen_logic": ["## 用户路径", "## 事件", "## 状态", "## 刷新时机", "## 生命周期"],
    "data_design": ["## 配置数据", "## 玩家 / 服务端数据", "## 运行时数据", "## Model", "## Services"],
    "generation_plan": ["## Prefabs", "## Scripts", "## View 导出字段", "## 手写区", "## 覆盖策略"],
    "implementation_sync": ["## 程序修改", "## Prefab 差异", "## 代码差异", "## 已更新文档"],
    "qa_test_cases": ["## 冒烟测试", "## 功能测试", "## 状态测试", "## 边界测试"],
    "final_upload_package": ["## 来源清单", "## 系统最终口径", "## 实现同步结论"],
}

VALID_STATUS = {"draft", "reviewing", "approved", "stale", "generated", "synced", "archived"}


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


def validate(path: Path) -> list[str]:
    text = path.read_text(encoding="utf-8-sig")
    meta = frontmatter(text)
    errors = []
    artifact = meta.get("artifact")
    status = meta.get("status")
    if not artifact:
        errors.append("missing frontmatter artifact")
    if not status:
        errors.append("missing frontmatter status")
    elif status not in VALID_STATUS:
        errors.append(f"invalid status: {status}")
    for marker in REQUIRED.get(artifact, []):
        if marker not in text:
            errors.append(f"missing section: {marker}")
    if status == "approved" and re.search(r"\b(?:TODO|TBD)\b|待补充", text, re.IGNORECASE):
        errors.append("approved artifact still contains unresolved placeholder")
    return errors


def main() -> int:
    parser = argparse.ArgumentParser()
    parser.add_argument("root", help="SystemWorkshop root or one system directory")
    args = parser.parse_args()
    root = Path(args.root)
    files = sorted(
        path for path in root.rglob("*.md")
        if ".codex-skill-staging" not in path.parts and path.name != "AGENTS.md"
    )
    failed = False
    for path in files:
        errors = validate(path)
        if not errors:
            continue
        failed = True
        print(f"{path.relative_to(root)}:")
        for error in errors:
            print(f"  - {error}")
    if not files:
        print("No system Markdown files found")
        return 0
    if failed:
        return 1
    print(f"Validated {len(files)} Markdown files")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
