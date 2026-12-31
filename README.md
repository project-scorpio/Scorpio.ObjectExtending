# Scorpio.ObjectExtending

[![CI](https://github.com/project-scorpio/Scorpio.ObjectExtending/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/project-scorpio/Scorpio.ObjectExtending/actions/workflows/ci.yml)
[![Quality Gate](https://sonarcloud.io/api/project_badges/measure?project=project-scorpio_Scorpio.ObjectExtending&metric=alert_status)](https://sonarcloud.io/summary/new_code?id=project-scorpio_Scorpio.ObjectExtending)
[![License](https://img.shields.io/badge/license-MIT-blue.svg)](LICENSE)

`Scorpio.ObjectExtending` 为 Scorpio 对象提供**动态附加属性、扩展元数据和按定义规则复制属性的能力**。可扩展对象用额外属性字典保存运行时字段；应用用集中的注册表声明这些字段的类型、校验特性、默认值和映射约束；映射器据此在 DTO、实体或字典之间复制数据。

> 当前为独立预览版 `0.1.0-preview.1`，目标框架为 `netstandard2.0` 与 `net10.0`，依赖 `Scorpio 0.1.5`。尚未上传公共 NuGet 源。

## 安装

公开版本发布后，使用 .NET CLI 安装：

```text
dotnet add package Scorpio.ObjectExtending --version 0.1.0-preview.1
```

当前可从源码构建。仓库在存在同级 `Scorpio.Core` 源码时默认使用项目引用；独立 checkout 使用 `Scorpio` 的 NuGet 包。详见[构建与发布](docs/build-and-release.md)。

## 核心模型

| 组件 | 职责 |
| --- | --- |
| `IHasExtraProperties` / `ExtensibleObject` | 约定与默认基类：通过 `ExtraPropertyDictionary` 携带动态属性 |
| `ObjectExtensionManager.Instance` | 应用级扩展定义注册表，按 CLR 类型查询 `ObjectExtensionInfo` |
| `ObjectExtensionInfo` / `ObjectExtensionPropertyInfo` | 描述某类型的扩展属性、声明类型、校验特性、默认值及配置 |
| `ExtraPropertyDictionary` 与 `Scorpio.Data` 扩展 | 强类型读取、写入、移除、填充默认值，以及回写到常规属性 |
| `ExtensibleObjectMapper` | 根据源/目标类型定义，把额外属性复制到对象或普通字典 |
| `ObjectExtendingModule` | 模块标记，供 Scorpio 模块化装配识别 |

```mermaid
flowchart LR
    O[ExtensibleObject / IHasExtraProperties] --> D[ExtraPropertyDictionary]
    R[ObjectExtensionManager.Instance] --> I[ObjectExtensionInfo]
    I --> P[ObjectExtensionPropertyInfo<br/>类型 / 特性 / 默认值 / 配对映射规则]
    D --> M[ExtensibleObjectMapper]
    R --> M
    M --> T[目标对象或普通字典]
```

## 快速开始

### 1. 声明类型和扩展属性

```csharp
using Scorpio.Data;
using Scorpio.ObjectExtending;

// 继承 ExtensibleObject 的实例在构造时填充已注册默认值；传入 false 可延迟填充。
public sealed class Product : ExtensibleObject
{
    public Product() : base(false) { }
}

public sealed class ProductDto : ExtensibleObject
{
    public ProductDto() : base(false) { }
}

ObjectExtensionManager.Instance
    .AddOrUpdateProperty<Product, string>("Vendor")
    .AddOrUpdateProperty<ProductDto, string>("Vendor")
    .AddOrUpdateProperty<Product, int>("Stock", property =>
    {
        property.DefaultValue = 10;
    });
```

`AddOrUpdateProperty<TObject, TProperty>` 为指定对象类型登记强类型定义；重复登记同一名称会更新已有定义，而不会重复添加属性。注册表也可用 `AddOrUpdate(type, ...)`、`AddOrUpdate(typeArray, ...)` 和 `AddOrUpdateProperty` 的非泛型重载处理运行期类型。

### 2. 读写、默认值和物化

```csharp
var product = new Product();
var quantity = product.GetProperty<int>("Stock", 1); // 未保存值时使用兜底参数

product.SetProperty("Vendor", "Pluto Studio");
product.SetProperty("Stock", 42);
bool hasVendor = product.HasProperty("Vendor");       // true

product.RemoveProperty("Vendor");                     // 返回 product，可链式调用

product.SetDefaultsForExtraProperties();               // 仅填充缺失的定义默认值
object stored = product.ExtraProperties["Stock"];     // 42（已有值不被默认值覆盖）

var dto = new ProductDto();
ExtensibleObjectMapper.MapExtraPropertiesTo(product, dto);
string vendor = dto.GetProperty<string>("Vendor");    // "Pluto Studio"
int stock = dto.GetProperty<int>("Stock");            // 42
```

`GetProperty<T>` 支持基元类型、枚举、`Guid`、`string` 及其可空形式，并使用不变文化进行转换；需要复杂对象时读取非泛型的 `GetProperty` 后自行转换。`ExtensibleObject()` 默认立即用运行时类型的注册定义填充默认值；`new ExtensibleObject(false)` 不填充。任意实现 `IHasExtraProperties` 的类型都可调用扩展方法。

`SetExtraPropertiesToRegularProperties()` 将名称相同的额外属性写入目标对象的可写常规属性，并在写入成功后移除该额外项；类型不兼容或 setter 抛错时异常会向外传播。它适合物化动态数据，不负责反向提取常规属性。

### 3. 字典与额外属性之间的映射

```csharp
var values = new Dictionary<string, object> { ["Vendor"] = "Pluto Studio" };
var dto = new ProductDto();
ExtensibleObjectMapper.MapExtraPropertiesTo<Product, ProductDto>(values, dto.ExtraProperties);
```

源对象和目标对象重载要求实现 `IHasExtraProperties`；字典重载显式给出源/目标类型以查找定义。复制按引用赋值，不负责深拷贝；目标中已有的同名项会被源值覆盖，未命中的目标项保留。映射不会自动验证属性值的运行时类型，调用方应保证值可赋给声明类型。

## 定义、默认值与校验特性

- `ObjectExtensionPropertyInfo` 保存 `Name`、声明 `Type`、所属 `ObjectExtension`、`Attributes`、`Configuration`、`DefaultValue`、`DefaultValueFactory` 和 `CheckPairDefinitionOnMapping`。
- 非可空基元类型和枚举的新定义会自动添加 `[Required]`；枚举（含可空枚举）还会添加 `EnumDataType` 特性。`Attributes` 可在注册回调中继续修改。
- `DefaultValue` 初始为声明类型的 CLR 默认值；`GetDefaultValue()` 优先调用 `DefaultValueFactory`，否则转换 `DefaultValue` 或类型默认值。工厂和值通过 `Convert.ChangeType` 转为声明类型。
- `ObjectExtensionInfo.GetProperties()` 返回按属性名排序的不可变快照；`GetPropertyOrNull`、`HasProperty` 用于查询。管理器本身的 `GetExtendedObjects()` 返回当前已注册扩展的不可变快照。
- `ObjectExtensionManager.Instance` 是进程级可变注册表；应在应用启动阶段集中配置。管理器、类型和属性上的 `Configuration` 是供上层模块存放约定的键值容器，本库不解释其业务含义。

## 属性复制规则

### 默认：按已声明的配对关系判断

调用 `MapExtraPropertiesTo` / `CanMapProperty` 时省略 `definitionChecks`，每个属性独立判断：

| 源定义 | 目标定义 | 是否复制 |
| --- | --- | --- |
| 存在 | 存在 | 是 |
| 存在 | 不存在 | 仅当源属性的 `CheckPairDefinitionOnMapping == false` |
| 不存在 | 存在 | 仅当目标属性的 `CheckPairDefinitionOnMapping == false` |
| 不存在 | 不存在 | 否 |

`CheckPairDefinitionOnMapping` 为 `true` 或 `null` 时都要求有对应定义；`false` 明确允许单侧定义向没有声明的一侧复制。`ignoredProperties` 中的名称始终不复制（名称区分大小写）。

### 显式选择检查范围

传入 `MappingPropertyDefinitionChecks` 后改用标志检查，不再应用上面的配对规则：

| 值 | 复制条件（除 ignored 外） |
| --- | --- |
| `None` | 不要求任何定义，复制字典中的全部源项 |
| `Source` | 源类型必须声明了同名扩展属性 |
| `Destination` | 目标类型必须声明了同名扩展属性 |
| `Both` | 源和目标类型都必须声明了同名扩展属性 |

该规则允许在已知结构的 DTO/实体之间采用显式定义筛选，也可用 `None` 做纯字典搬运。无论使用哪种检查，目标已有值都会被覆盖。

## 目标框架与依赖

- `netstandard2.0`：适用于 .NET Framework、旧版 .NET Core 等兼容消费者。
- `net10.0`：适用于现代 .NET。
- 两个目标框架都依赖 `Scorpio 0.1.5`；包版本独立于 `Scorpio.Core` 的版本，预览版的依赖固定为 `0.1.5`，不会随每日构建漂移。

## 从旧版迁移

本包从旧 `scorpio` 仓库的 ObjectExtending 模块迁移而来，保留 `ExtraPropertyDictionary`、扩展定义和映射 API 的主要行为。它是独立打包的新版本，不承诺与旧程序集二进制兼容；升级时应替换包引用，并显式在启动阶段配置 `ObjectExtensionManager.Instance`。

1. 对象继续实现 `IHasExtraProperties` 或继承 `ExtensibleObject`；已有常规属性保持不变。
2. 将所有 `AddOrUpdateProperty` 和默认值/特性配置集中到启动流程；定义必须在读取默认值、构造 `ExtensibleObject` 或映射之前登记。
3. 默认映射现在优先读取已注册定义；依赖单边属性的映射需显式设置 `CheckPairDefinitionOnMapping = false`，或传入合适的 `MappingPropertyDefinitionChecks`。
4. `GetProperty<T>` 的类型转换、`SetDefaultsForExtraProperties` 和 `SetExtraPropertiesToRegularProperties` 沿用旧模块的主要契约；运行时仍应测试自己的 DTO 与类型兼容性。
5. 旧项目若还依赖已拆分的模块，请分别引用对应的新包，而不是保留旧框架整体引用。
6. 新版本移除了 `ExtensibleObject` 与 `ExtraPropertyDictionary` 上旧的 `[Serializable]` 二进制序列化元数据；业务对象若需要持久化，请使用显式契约、DTO 和适配的序列化器，不要依赖旧式二进制序列化。

## 构建与质量

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\build.ps1 --openCoverage=false
```

本地正式入口实测：**206 个单元测试全部通过**，其中保留旧模块的 195 个测试并新增 11 个边界/行为测试。Debug 构建的 OpenCover 报告为 **348/348 序列点（100%）、80/80 分支（100%）**，只统计 `Scorpio.ObjectExtending` 自身程序集。真实 GitHub Actions 与 SonarCloud 分析成功；SonarCloud 实测 Coverage **100.0%**，Reliability / Security / Maintainability 均为 **1.0**，Bugs 0、Vulnerabilities 0，质量门 **OK**。完整记录见[验证记录](docs/verification.md)，版本与发布流程见[构建与发布](docs/build-and-release.md)。

## 许可

[MIT](LICENSE) © Pluto Studio
