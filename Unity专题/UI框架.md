# UI 框架

目标：以 KradGame 当前 UI/MVC 实战框架为参考，剥离可复用的 UI 系统核心，并通过自定义资源加载适配层接入自己的项目。

## 当前选择

采用方案二：UI/MVC 框架迁移，资源后端重新适配。

核心方向：

```text
你的项目业务 / UI
  -> UGUIMVC 核心
    -> BaseResLoader
      -> 自己项目的 ResLoaderService
        -> Resources / YooAsset / Addressables
```

这个方案不直接搬 KradGame 的完整资源系统，也不先做学习版框架。目标是用真实项目方式迁移：先跑通 UI，再接对象池，再接资源后端，最后再接热更。

## 为什么选这个方案

KradGame 的 UI/MVC 框架和资源系统是解耦的。UI 框架通过 `BaseResLoader.GetResInstance<T>()` 获取 prefab，不直接依赖 `XGAsset.ResourceSystem` 或旧 `ResourceManager`。

这样做的价值是：

- UI 框架可以复用到不同项目。
- 资源后端可以替换，不影响 UI Controller 写法。
- 后续接热更时，业务仍然只关心资源路径。
- 可以逐步迁移，不需要一次性搬完整 KradGame 工程生态。

代价是：

- 需要明确启动注册顺序。
- `BaseResLoader` 是静态入口，未注册时要有错误保护。
- UI Controller 的 `GetResource()` 依赖运行时路径，资源缺失需要工具或日志辅助检查。
- 异步加载、对象池和热更不能一开始全塞进来，否则迁移复杂度会失控。

## 第一阶段目标

第一阶段只追求一件事：在自己的 Unity 项目中，用迁移后的 UI/MVC 核心打开一个 Demo UI。

验收标准：

```text
1. 项目启动时注册 ResLoaderService。
2. BaseResLoader 能拿到当前项目的资源加载实现。
3. DemoController.GetResource() 返回 UI prefab 路径。
4. OpenUI<DemoController>() 能创建 prefab 并挂载 Controller。
5. OnUIInit / OnUIOpen / OnUIClose 生命周期能正常触发。
6. CloseUI 后节点和事件没有明显残留。
```

第一阶段暂不接：

```text
对象池
热更
分包下载
场景加载框架
KradGame 业务 Controller
UIGNGBaseController 项目特化能力
```

## 建议迁移文件

优先迁移 UGUIMVC 的核心运行时代码：

```text
UIBaseController.cs
UIBaseModel.cs
UIBaseView.cs
UIBaseScene.cs
UICreation.cs
UIModelManager.cs
UIEmptyController.cs
NameUI.cs
IUIBeforeOpenPrepare.cs
UIEasyList.cs
UIEasyListItemController.cs
UIRoot.cs
UISafeAreaRoot.cs
UISafeAreaPanel.cs
UICanvasReorder.cs
UIEventTrigger.cs
UIItemReference.cs
UIItemVariable.cs
UIItemGroup.cs
```

资源抽象保留：

```text
IResLoader
BaseResLoader
IResService（可选，若项目需要 ServiceManager）
```

第一阶段可以先不迁移 `PendingRequestHelper`，它更偏协议请求 pending 管理，不是 UI 框架启动必需能力。

## 需要改造的依赖

KradGame 的 UGUIMVC 依赖这些项目工具：

```text
BSLog
SimplePool
AddMissingComponent
SetGameObjectActive
UGUIExt 扩展方法
UIButtonSound
GameEngine / BaseGame 相关类型
FH.UI 相关类型
```

迁移时不要把所有依赖都硬搬。建议处理方式：

```text
BSLog -> 替换为 UnityEngine.Debug 或自己的 Log 工具
SimplePool -> 第一版可替换为 new List / Clear，后续再补轻量池
AddMissingComponent -> 自己实现一个 Component 扩展方法
SetGameObjectActive -> 自己实现一个 GameObject 扩展方法
UIButtonSound -> 第一版移除或做空实现
GameEngine / BaseGame -> 第一版不接场景框架时先隔离
FH.UI -> 检查具体用途，必要时替换为本项目 UI 类型
```

原则：第一版只保留 UI 生命周期和打开关闭能力，其他依赖先降级或隔离。

## 自定义资源加载适配层

第一版可以先写一个最小 `ResourcesResLoader`：

```csharp
public sealed class ResourcesResLoader : IResLoader
{
    public T GetRes<T>(string resPath) where T : class
    {
        return Resources.Load(resPath) as T;
    }

    public T GetResInstance<T>(string resPath) where T : class
    {
        var prefab = Resources.Load<GameObject>(resPath);
        if (prefab == null)
            return null;

        var go = Object.Instantiate(prefab);
        if (typeof(Component).IsAssignableFrom(typeof(T)))
            return go.GetComponent(typeof(T)) as T ?? go.AddComponent(typeof(T)) as T;

        return go as T;
    }
}
```

启动时注册：

```csharp
BaseResLoader.m_resloader = new ResourcesResLoader();
```

等 UI 打开关闭跑通后，再把 `ResourcesResLoader` 换成 `YooAssetResLoader` 或 `AddressablesResLoader`。

## 后续资源后端选择

推荐路线：

```text
Demo 阶段：Resources
实战阶段：YooAsset 或 Addressables
商业热更阶段：YooAsset / 自研资源系统 / 公司资源系统
```

选择 YooAsset 的理由：更贴近商业项目热更、分包、下载、缓存管理场景。

选择 Addressables 的理由：Unity 官方生态，团队接受度更高，文档和编辑器集成更标准。

无论选择哪个后端，UI 层都不应该直接调用资源后端，而是继续通过 `BaseResLoader` 或项目自己的资源服务入口。

## Boot 资源与 Runtime 资源

迁移时必须分清两类资源：

```text
Boot 资源：
启动入口、热更 UI、PatchSettings、最小初始化配置。
这些必须在资源系统初始化前可用，可以放 Resources 或 StreamingAssets。

Runtime 资源：
正式 UI prefab、配置表、场景、特效、音频。
这些应该在资源系统初始化完成后，通过资源后端加载。
```

KradGame 也是这个思路：启动入口用 `Resources`，正式资源走 `ResourceSystem`。

## 第一版目录建议

在自己的 Unity 项目中可以这样放：

```text
Assets/Scripts/Framework/UI/MVC/
Assets/Scripts/Framework/UI/Runtime/
Assets/Scripts/Framework/Resource/
Assets/Scripts/Game/UI/Demo/
Resources/UI/Demo/DemoPanel.prefab
```

第一版不要追求目录完美，只要边界清楚：UI 框架、资源适配、业务 Demo 分开即可。

## 风险清单

迁移时重点检查：

```text
1. BaseResLoader 是否在任何 UI 打开前完成注册。
2. Controller.GetResource() 返回路径是否和资源后端规则一致。
3. UI prefab 上是否已经挂了 Controller，或需要运行时 AddComponent。
4. OnUIOpen 注册的事件是否在 OnUIClose 反注册。
5. CloseUI 后子 Controller 是否一起关闭。
6. Demo 连续打开关闭 20 次是否有重复事件、残留节点、异常日志。
7. 资源加载失败时是否有明确错误，而不是静默返回 null。
```

## 下一步实践

下一步先做第一阶段 Demo：

```text
1. 准备一个干净 Unity 项目。
2. 迁移 UGUIMVC 最小文件集。
3. 补齐 Log、Pool、Component 扩展等最小依赖。
4. 写 ResourcesResLoader 并注册。
5. 创建 DemoController + DemoPanel.prefab。
6. 从一个入口脚本调用 OpenUI<DemoController>()。
7. 验证打开、关闭、生命周期日志。
```

这一步完成后，再讨论对象池和 YooAsset / Addressables 接入。
