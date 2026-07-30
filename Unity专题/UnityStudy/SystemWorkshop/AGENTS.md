# 系统工坊工作区

当用户消息以 `系统工坊：` 开头、明确说“系统工坊”，或询问系统工坊流程时，进入本工作区的 Unity 系统开发流程。

优先读取：

1. `.codex-skill-staging/系统工坊/SKILL.md`
2. `.codex-skill-staging/unity-system-agent/SKILL.md`
3. `.codex-skill-staging/program-design-rules/SKILL.md`

## 路径

- 系统工坊根目录：当前目录。
- Unity 工程：`../Unity实践`。
- 系统过程产物：`systems/<系统名>/`。
- UI 生成规格：`specs/`。
- Unity 实现快照：`snapshots/`。

## 约束

- 没有已确认的生成计划，不覆盖 Unity 现有文件。
- 项目规则和当前工程代码优先于通用经验。
- 系统过程文档按需生成，不预先复制其他项目的系统资料。
- Unity 生成后必须导出实现快照，并把实际改动同步回当前系统产物。
- 生成代码使用 `ZTFramework.UI`，Prefab 默认放在 `Assets/Resources/UI`。

如果用户只问流程，回答：

1. 项目规则
2. 功能文档拆解与澄清
3. 界面设计完善与工程拆分
4. 界面逻辑
5. 数据设计
6. 生成计划
7. Unity 生成
8. 实现同步
9. QA 用例
10. 最终上传包
