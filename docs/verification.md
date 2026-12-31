# 验证记录

记录日期：2026-12-31（Asia/Shanghai）。验证对象为从旧 `scorpio` 仓库迁移的独立预览包 **`Scorpio.ObjectExtending 0.1.0-preview.1`**，依赖 `Scorpio 0.1.5`。下文区分实际执行的本地检查与远端验证状态。

## 范围与兼容性

- 迁移的是旧框架的 ObjectExtending 能力：动态额外属性、扩展元数据定义、注册表、默认值/校验特性、额外属性映射。旧 `scorpio` 中其他模块不在本包内。
- 新仓库位置 `D:\source\project-scorpio\Scorpio.ObjectExtending`，从相同项目模板初始化；Cake、ReportGenerator、SonarScanner 和 GitHub Actions 配置统一。旧仓库及其他新项目未在本轮修改。
- 旧模块的 9 个测试源码文件（195 个测试）迁入新测试工程。另新增 11 个边界/行为测试，共 **206** 个；未删减旧测试的断言来换取通过率。
- 迁移保持公共 API 的主要名称和行为，但新包是独立预览版，不承诺二进制兼容或旧模块二进制直接替换。

## 本地构建、测试与覆盖率

| 检查 | 实际结果 |
| --- | --- |
| 官方入口 `powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\build.ps1 --openCoverage=false` | 退出 0；Clean → Build → Test → ReportGenerator；源码和测试输出 **0 warning / 0 error**；本地无 `SONAR_TOKEN`，Sonar 阶段未执行 |
| Debug 测试 | `Scorpio.ObjectExtending.Tests.dll (net10.0)`：**206 passed / 0 failed / 0 skipped**，约 0.14 秒 |
| Debug 官方 OpenCover | `TestResults\9901d956-092c-4988-90b7-6a9d7aee1c2d\coverage.opencover.xml`；根 `Summary`：**348/348 序列点 = 100%**、**80/80 分支 = 100%**；11/11 类、46/46 方法命中；只有一个产品模块 `Scorpio.ObjectExtending` |
| HTML 报告 | ReportGenerator 生成 `.coverreports/index.html`；`-assemblyfilters:+Scorpio.ObjectExtending` 确保仅展示本库，不混入 Core 或测试 |
| 测试边界 | 新增测试覆盖复制构造与空参校验、注册表查询/快照隔离、重复属性更新、默认配对规则（双向、单侧可选项、必选项、未登记）以及 `MappingPropertyDefinitionChecks` 的 `Both`/`None`/ignored 路径 |
| 兼容编译 | 源码项目 `netstandard2.0;net10.0` 两个目标均构建通过；测试针对 `net10.0` |

迁移恢复过程中修正了新克隆中的编译问题：借助 Core 的项目源代码恢复缺失的命名空间引用，按仓库 `.editorconfig` 修正静态字段命名；没有更改旧测试的预期行为。测试基建沿用 xUnit、Shouldly 与 coverlet.collector；运行期覆盖率由固定版本 Cake 工具链自动收集。

首轮真实 CI/Sonar 后，根据平台针对自有源码的反馈做了小范围现代化：移除 `ExtensibleObject` 与 `ExtraPropertyDictionary` 上旧的 `[Serializable]` 二进制序列化元数据，将两处泛型空值比较改为模式匹配，并让两处 `GetOrAdd` lambda 使用自己的参数。这些改动不改变属性和映射行为；随后重新执行官方本地构建、测试和打包，仍为 206 个测试通过、覆盖数据 100%。

覆盖率口径：读取官方 OpenCover XML 根 `Summary` 的 `visitedSequencePoints/numSequencePoints` 与 `visitedBranchPoints/numBranchPoints`。Debug 的 348 个序列点、80 个分支全部命中；Release 优化会改变可记录点数，不能与 Debug 直接混比。CI 的 Sonar 会排除外部 `Scorpio.Core` 和构建脚本，但不会排除本库产品代码。

## 本地打包验证

在仓库目录以模拟 tag 环境执行 `--target=Package --openCoverage=false`（不进入 Publish）：

```text
GITHUB_ACTIONS=true
GITHUB_REF=refs/tags/v0.1.0-preview.1
GITHUB_REF_NAME=v0.1.0-preview.1
GITHUB_EVENT_NAME=push
GITHUB_RUN_NUMBER=1
```

| 检查 | 实际结果 |
| --- | --- |
| 任务与测试 | 退出 0；Clean → Sonar（无 token，警告并回退）→ Release Build/Test → ReportGenerator → Package；Release 测试仍为 **206 passed / 0 failed / 0 skipped**，约 0.14 秒；构建 0 warning / 0 error |
| Release OpenCover | 根 `Summary`：**238/238 序列点 = 100%**、**80/80 分支 = 100%**，11/11 类、46/46 方法；点数因 Release 优化少于 Debug |
| 生成产物 | `artifacts/Scorpio.ObjectExtending.0.1.0-preview.1.nupkg`（34,413 字节）及 `.snupkg`（21,537 字节）；仅在本地生成，未上传任何源 |
| 普通包内容 | `lib/netstandard2.0/Scorpio.ObjectExtending.dll`、`.xml`；`lib/net10.0/Scorpio.ObjectExtending.dll`、`.xml`；`README.md`；`Scorpio.ObjectExtending.nuspec`；核心属性元数据。没有测试 DLL、旧源码或构建脚本 |
| nuspec | id `Scorpio.ObjectExtending`，version `0.1.0-preview.1`，MIT，repository `https://github.com/project-scorpio/Scorpio.ObjectExtending`；两个目标框架依赖均为 `Scorpio 0.1.5`，没有误带入内部测试依赖 |
| 嵌入的 README | 解包确认标题为 `# Scorpio.ObjectExtending`，包含本次 348/348 覆盖数据，不含旧 `Scorpio.Setting` 残留 |
| 符号包 | 只包含两个目标框架的 `.pdb`、nuspec 和打包元数据，无测试符号 |

本地 tag 模拟只验证版本计算、构建、打包和元数据，不等于真实 CI、公共 NuGet 推送或独立消费者安装。

## 真实 GitHub Actions 与 SonarCloud

- 新仓库已创建为公开的 `project-scorpio/Scorpio.ObjectExtending`，初始工作分支为 `main`。首轮运行流水线成功，SonarCloud 实际为整个程序集给出 **100% 覆盖率**并确认只包含本库代码；同时发现新 Sonar 项目的默认分支被错误标为 `master`，自有的 2 个 reliability BUG（S2955）与 1 个 MAJOR VULNERABILITY（S5766）使门禁失败。已在源码中修复这些问题，而不是关闭规则或放宽阈值。
- 用只运行一次的治理工作流让 SonarCloud 重新建立 `main` 为 LONG 默认分支并删除误建的短期分支；治理运行 [52966361696](https://github.com/project-scorpio/Scorpio.ObjectExtending/actions/runs/52966361696) 成功，临时工作流已删除，不计入交付。
- 修复提交 `5d22d677ac564b1efe0a3a26f33c5a384f23316d` 的真实 CI run [52966458451](https://github.com/project-scorpio/Scorpio.ObjectExtending/actions/runs/52966458451) 成功：Windows / .NET 10 job 从 12:41:14Z 到 12:43:50Z，检出本仓库与 Core v0.1.5、Release 构建/测试、Sonar 扫描及报告上传全部成功；测试报告 artifact `test-results-2-1` 为 215,559 字节。未创建版本 tag，也未发包到任何 NuGet 源。
- SonarCloud 对提交 `5d22d67` 的分析（2026-12-31T12:43:25Z）实测：**Coverage 100.0%**（line 100.0%、branch 100.0%）；`lines_to_cover=238`、`uncovered_lines=0`、`ncloc=862`；Reliability / Security / Maintainability 评级均为 **1.0**，bugs=0、vulnerabilities=0、code smells=45。剩余非阻断项都是代码风格/脚本诊断，不属于功能缺陷或安全漏洞；产品代码覆盖率未通过排除项或阈值调整来抬高。
- 为同一次 CI 运行执行了第二次 attempt（仍为提交 `5d22d67`，成功，更新至 2026-12-31T12:48:39Z），SonarCloud 主导出在 12:47:58Z 更新后，质量门状态为 **OK**：New Reliability Rating 1、New Security Rating 1、New Maintainability Rating 1、New Security Hotspots Reviewed 100%。首次分析用于新长期分支基线，默认分支已正确为 `main`；此后不再保留治理临时文件。
