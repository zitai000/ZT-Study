---
name: unity-system-agent
description: 系统工坊。把策划案、交互资料和项目规则推进为可审核的 Unity 系统实现、快照和 QA 结果。
metadata:
  short-description: Unity 系统开发全流程
---

# 系统工坊

## 核心原则

- Markdown 记录已确认的业务口径；Unity 工程记录真实实现。
- 未确认的生成计划不能覆盖现有 Unity 文件。
- 上游口径变化时，下游产物标记为 `stale`。
- 项目当前代码优先于旧项目经验。
- 不复制其他项目的系统文档、历史生成脚本和业务数据。
- 界面拆分只到程序拥有独立生命周期、动态创建、复用或状态管理的层级。

## 工作区

```text
SystemWorkshop/
  systems/<系统名>/
    00_规则/
    01_功能/
    02_界面/<ScreenName>/
    03_数据/
    04_生成/
    05_实现同步/
    06_QA/
    99_归档/
  specs/
  snapshots/
  .codex-skill-staging/
../Unity实践/
```

## 五个确认门

1. 项目规则确认：确认框架、路径、命名和生成边界。
2. 功能口径确认：确认范围、关键规则、页面和阻塞疑问。
3. 界面拆分确认：确认 Panel、Item、State、动态槽位和生命周期。
4. 生成执行确认：确认文件清单、覆盖方式和 Prefab 规格。
5. 最终验收确认：基于可运行结果、快照和 QA 结论确认。

## 十步流程

### 1. 项目规则

读取 `program-design-rules`、Unity 工程和已有框架。项目缺失的规则写入当前系统的 `needs_input`，不要猜测。

### 2. 功能文档拆解与澄清

输出功能目标、范围、术语、实体、功能点、主流程、分支、状态机、数据口径、外部系统、异常边界和验收点。

### 3. 界面设计完善与工程拆分

每个大界面输出一个 Breakdown，确认布局区域、Panel、Item、State、动态 Prefab、固定节点、弹窗和入口出口。

全屏界面优先使用：

```text
<Root>
  Window
  Safearea
    Top
    Middle
      Left
      Center
      Right
    Bottom
```

`Window` 只承载背景；交互和动态节点放在 `Safearea`。没有对应区域时可以省略。

### 4. 界面逻辑

记录事件、展示状态、数据绑定、刷新时机、生命周期、异步失败和验证点。View 不承载业务状态，Controller 协调流程，Model 保存 UI 所需状态。

### 5. 数据设计

区分配置、玩家/服务端数据和运行时状态；定义 Model、Service、事件、缓存、校验和生命周期。不要建立两份相似数据真相。

### 6. 生成计划

列出将创建或修改的 Prefab、脚本、View 字段、Mock 和测试。每个现有文件必须说明覆盖、复用或克隆策略。

### 7. Unity 生成

1. 将批准后的 UI 规格写入 `specs/*.json`。
2. 在 Unity 执行 `Tools/System Workshop/Generate UI Prefabs From Spec`。
3. Prefab 默认生成到 `Assets/Resources/UI`。
4. View 默认生成到 `Assets/Scripts/Game/Generated/UIViews`。
5. 业务 Controller、Model 放在 `Assets/Scripts/Game`。
6. 当前只使用 Unity UGUI 标准组件与 `ZTFramework.UI`。

支持的节点角色：

`Group`、`GameObject`、`RectTransform`、`Text`、`Image`、`Button`、`Toggle`、`ScrollRect`、`Mask`、`HorizontalLayoutGroup`、`VerticalLayoutGroup`、`GridLayoutGroup`、`ContentSizeFitter`、`LayoutElement`。

导出字段必须设置 `exportName`；同一 Prefab 内名称必须唯一。工具生成 `UIItemVariable`，随后调用 `ZTViewExporter` 生成 View。

### 8. 实现同步

在 Unity 选择 Prefab 或目录，执行 `Tools/System Workshop/Export Implementation Snapshot`。读取 `snapshots/*.json`，把 Prefab 层级、组件、View 字段和程序实际调整同步回当前系统。

### 9. QA 用例

至少覆盖冒烟、主要功能、状态切换、边界、加载失败和回归路径。能自动化的校验优先自动化。

### 10. 最终上传包

运行 `bundle_system_docs.py` 把过程产物合成一份归档。归档用于交付，过程文件继续保留用于审核和回退。

## Prefab 拆分规则

- Panel：完整界面、独立弹窗或有独立生命周期的子页面。
- Item：运行时动态创建、池化、数据绑定或跨界面复用的重复单元。
- State：复杂、可复用或由独立 Controller 管理的状态块。
- 普通布局容器、背景和固定文字图片组不拆 Prefab。
- 动态 Prefab 必须说明宿主、数据来源、创建时机和释放时机。
- 同一 Prefab 的 `UIItemVariable.ExportName` 必须显式且唯一。

## 审核要点

- 功能点能映射到页面、状态或后台逻辑。
- 所有按钮、Toggle 和列表操作都有事件及失败路径。
- 配置、服务端数据和运行时状态职责清晰。
- 生成文件都有来源，手写区和覆盖方式明确。
- 全屏 Panel 的交互节点位于 `Safearea`。
- Unity 生成后完成编译、View 导出和实现快照。
- 实现差异已经同步，QA 用例覆盖玩家可见行为。

## 脚本

```powershell
python .codex-skill-staging/unity-system-agent/scripts/init_system_docs.py . --system <系统名>
python .codex-skill-staging/unity-system-agent/scripts/validate_docs.py .
python .codex-skill-staging/unity-system-agent/scripts/mark_stale.py . --changed <相对路径>
python .codex-skill-staging/unity-system-agent/scripts/bundle_system_docs.py . <系统名>
```
