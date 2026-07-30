# UI 框架

## 实践目标

在 Unity 中建立一套可持续学习和复用的 UI/MVC 框架：

- Controller 负责界面流程和生命周期。
- View 负责组件引用与显示。
- Model 负责界面运行状态。
- Resource 层负责资源获取、实例创建和释放。
- 业务代码只依赖框架抽象，不直接绑定具体资源后端。

当前工程目录：

```text
Assets/Scripts/ZTFramework/UI/
Assets/Scripts/ZTFramework/Resource/
Assets/Scripts/ZTFramework/Core/
Assets/Scripts/Game/
Assets/Resources/UI/
```

## 当前架构

```text
业务入口
  -> UIManager / UICreation
    -> UIBaseController
      -> UIBaseView
      -> UIBaseModel
      -> BaseResLoader
        -> IResService
          -> IResLoader
            -> ResourcesResLoader
```

UI 层只通过 `BaseResLoader` 使用资源能力。资源实现可以根据项目阶段替换，Controller 和 View 不需要知道底层使用的是 `Resources`、YooAsset 还是 Addressables。

## MVC 职责

### Controller

- 打开和关闭界面。
- 组织 View 与 Model。
- 注册和注销交互事件。
- 协调资源请求、异步流程与子界面。
- 处理界面生命周期。

### View

- 保存 UGUI 组件引用。
- 提供展示和交互入口。
- 不保存业务真相。
- 不主动访问资源系统或外部 Service。

### Model

- 保存界面显示需要的运行时状态。
- 提供状态变化和刷新依据。
- 不复制配置或服务端数据形成第二份真相。

## 生命周期

建议保持清晰且可验证的顺序：

```text
创建 Controller
  -> 获取或创建 Prefab 实例
  -> 初始化 View
  -> OnUIInit
  -> OnUIOpen
  -> 刷新界面
  -> OnUIClose
  -> 注销事件
  -> 释放实例
```

关闭 UI 时优先调用资源服务的 `ReleaseInstance`。这样实例是否直接销毁、进入对象池，或交给资源系统回收，都由资源层统一决定。

## View 字段导出

需要由程序访问的节点挂载 `UIItemVariable`：

- `ExportName` 必须显式填写。
- 同一个 Prefab 内不能重名。
- `CustomExportTypeName` 必须对应节点上的真实组件。
- 普通布局和纯视觉节点不需要导出。

在 Unity 中选择单个 Prefab、多个 Prefab 或文件夹，执行：

```text
ZT Framework/UI/Export Selected View
```

工具会：

1. 递归查找 Prefab。
2. 校验导出字段。
3. 生成 `UIBaseView` 子类。
4. 写入 `UIItemReference`。
5. 在 Console 输出每个 Prefab 的成功、跳过或失败结果。

生成的 View 默认位于：

```text
Assets/Scripts/Game/Generated/UIViews/
```

## 资源注册

框架在加载 UI 前需要注册资源服务：

```csharp
BaseResLoader.CurrentService = new ResourcesResService();
```

注册的意义是把“使用资源”和“实现资源加载”分开：

- UI Controller 只表达需要哪个资源。
- `IResService` 负责实例的创建和释放。
- `IResLoader` 负责读取具体资源。
- 更换资源后端时，业务 UI 不需要整体改写。

未注册资源服务时应立即输出明确错误，避免资源请求静默失败。

## 资源阶段

### 当前阶段

使用 `ResourcesResLoader` 和 `ResourcesResService` 跑通：

- 同步加载。
- Prefab 实例化。
- UI 打开与关闭。
- 统一实例释放。
- View 字段生成。

### 对象池阶段

在 `IResService` 内增加对象池策略：

- 关闭 UI 时回收实例。
- 再次打开时重置并复用。
- 明确池容量和淘汰规则。
- 验证事件、状态和动画不会残留。

### 异步资源阶段

接入 YooAsset 或 Addressables 时，需要补充：

- 异步加载句柄。
- 重复请求合并。
- 引用计数。
- 加载取消。
- 下载和加载失败处理。
- 场景切换时的资源释放边界。

UI 层继续依赖资源抽象，不直接调用具体资源系统 API。

## 热更新思路

资源热更新通常分为：

```text
启动资源：
启动入口、更新界面、版本配置和最小初始化资源。

运行时资源：
正式 UI、场景、配置、特效和音频。
```

启动资源必须能在资源系统初始化前读取。运行时资源在版本检查、清单更新和必要下载完成后，由正式资源后端加载。

典型流程：

```text
启动
  -> 初始化本地资源能力
  -> 获取远端版本
  -> 更新资源清单
  -> 下载必要资源
  -> 切换正式资源服务
  -> 进入游戏
```

## 当前实践验收

```text
1. 启动时完成资源服务注册。
2. DemoController 能通过资源 ID 创建 UI。
3. View 字段可以自动生成并正确绑定。
4. UI 生命周期按预期触发。
5. 关闭 UI 时实例由资源服务统一释放。
6. 连续打开关闭 20 次没有重复事件和残留节点。
7. 资源不存在时有明确错误日志。
8. Unity 工程保持无编译错误。
```

## 后续实践顺序

```text
1. 完善 Demo UI 的打开、刷新和关闭。
2. 为资源服务加入轻量对象池。
3. 增加异步加载接口和加载状态。
4. 选择 YooAsset 或 Addressables 实现正式资源后端。
5. 验证版本更新、下载、缓存和资源释放。
6. 再结合场景加载框架验证跨场景生命周期。
```
