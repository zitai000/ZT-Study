#!/usr/bin/env python3
import argparse
from datetime import date
from pathlib import Path


def document(artifact: str, system: str, title: str, sections: list[str]) -> str:
    lines = [
        "---",
        f"artifact: {artifact}",
        f"system: {system}",
        "status: draft",
        f"updated_at: {date.today().isoformat()}",
        "---",
        "",
        f"# {title}",
        "",
    ]
    for section in sections:
        lines.extend([f"## {section}", ""])
    return "\n".join(lines).rstrip() + "\n"


def templates(system: str) -> dict[str, str]:
    return {
        f"01_功能/01_{system}.md": document(
            "system_map",
            system,
            system,
            [
                "功能目标", "系统范围", "术语表", "实体定义", "功能点清单",
                "主流程", "分支 / 异常流程", "状态机", "规则明细",
                "外部系统", "数据总览", "验收点", "AI 假设",
                "程序确认记录", "needs_input",
            ],
        ),
        f"01_功能/02_{system}页面清单.md": document(
            "page_inventory",
            system,
            f"{system} 页面清单",
            ["页面表", "功能覆盖关系", "缺失 / 不确定页面", "当前拆分队列"],
        ),
        f"03_数据/03_{system}数据设计.md": document(
            "data_design",
            system,
            f"{system} 数据设计",
            ["配置数据", "玩家 / 服务端数据", "运行时数据", "Model", "Services", "接口", "事件", "校验", "needs_input"],
        ),
        f"04_生成/04_{system}生成计划.md": document(
            "generation_plan",
            system,
            f"{system} 生成计划",
            ["Prefabs", "Scripts", "View 导出字段", "Mock 数据", "测试", "手写区", "覆盖策略", "重新生成规则"],
        ),
        f"05_实现同步/05_{system}实现同步.md": document(
            "implementation_sync",
            system,
            f"{system} 实现同步",
            ["已生成产物", "程序修改", "Prefab 差异", "代码差异", "已更新文档", "仍然过期"],
        ),
        f"06_QA/06_{system}QA用例.md": document(
            "qa_test_cases",
            system,
            f"{system} QA 用例",
            ["冒烟测试", "功能测试", "状态测试", "边界测试", "加载失败", "回归测试"],
        ),
    }


def main() -> int:
    parser = argparse.ArgumentParser()
    parser.add_argument("workspace_root", help="SystemWorkshop root")
    parser.add_argument("--system", required=True, help="System name")
    parser.add_argument("--force", action="store_true", help="Overwrite existing files")
    args = parser.parse_args()

    root = Path(args.workspace_root)
    system_root = root / "systems" / args.system
    for folder in ["00_规则", "01_功能", "02_界面", "03_数据", "04_生成", "05_实现同步", "06_QA", "99_归档"]:
        (system_root / folder).mkdir(parents=True, exist_ok=True)

    for relative_path, content in templates(args.system).items():
        path = system_root / relative_path
        if path.exists() and not args.force:
            continue
        path.parent.mkdir(parents=True, exist_ok=True)
        path.write_text(content, encoding="utf-8")

    print(f"Initialized {args.system} at {system_root}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
