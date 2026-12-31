# 构建、版本与发布

本文说明 `Scorpio.ObjectExtending` 的本地构建、覆盖率、版本管理与 GitHub Actions 流水线。当前版本为 **`0.1.0-preview.1`**，处于独立新仓库的预览阶段，**尚未上传 nuget.org、MyGet 或其他公共源**。已实际执行的检查及环境见[验证记录](verification.md)。

## 本地构建入口

需要 PowerShell（Windows PowerShell 5.1 或 PowerShell 7）或 Bash。`build.config` 指定最低 .NET SDK 版本 `10.0.100`；脚本会检查并复用满足条件的系统 `dotnet`，只有缺失或过旧时才安装到仓库本地 `.dotnet/`，不修改系统级 SDK。固定工具版本在 `.config/dotnet-tools.json`：Cake 6.2.0、ReportGenerator 5.5.11、SonarScanner 12.2.0。

```powershell
# 推荐：生成 HTML 报告但不打开浏览器
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\build.ps1 --openCoverage=false

# 单独构建 Release
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\build.ps1 --target=Build --configuration=Release
```

如果本机执行策略允许，也可以运行 `./build.ps1 --openCoverage=false`；`build.cmd` 是转发参数的 Windows 包装；Bash 环境使用 `./build.sh --openCoverage=false`。Cake 参数采用 `--target=...`、`--configuration=...`；未指定配置时本地默认 Debug、CI 默认 Release。

| 目标 | 本地默认 | GitHub Actions | 作用 |
| --- | --- | --- | --- |
| `Clean` | 执行 | 执行 | 清理源码/测试的 `bin`、`obj`、`artifacts/`、`TestResults/`、`.coverreports/` |
| `Build` | 执行 | Sonar 阶段内执行 | 逐项目构建 `src/**/*.csproj` 和 `test/**/*.csproj` |
| `Test` | 执行 | Sonar 阶段内执行 | 运行 net10.0 测试，收集 OpenCover 并生成 HTML 覆盖率报告 |
| `Sonar` | 条件不满足 | 执行 | 有 `SONAR_TOKEN` 时 `begin → Build + Test → end`；无令牌则警告并回退为 Build + Test |
| `Package` | 跳过 | tag 或 `dev` 且非 PR | 生成 `artifacts/Scorpio.ObjectExtending.<version>.nupkg` 与 `.snupkg` |
| `Publish` | 跳过 | tag 或 `dev` 且非 PR | 推送已生成包到配置的 NuGet 源 |
| `Default` | Clean → Build → Test + ReportGenerator | Sonar 及按条件 Package/Publish | `build.cake` 默认目标 |

本地默认目标不会执行 Sonar、打包或发布。显式调用 `--target=Package` 时如果因为分支/tag 条件不满足而被跳过，Cake 会报 `Could not reach target 'Package' since it was skipped due to a criteria.` 并以非零状态退出，这是预期行为，可用模拟 tag 环境或直接 `dotnet pack` 检查包。

本仓库不创建 `.sln`；Build、Test、Package 分别遍历 `src`、`test` 与 `src` 下的项目，避免解决方案配置不一致。源码项目多目标为 `netstandard2.0;net10.0`，测试项目为 `net10.0`。

## 依赖模式

`Directory.Build.props` 根据同级 `Scorpio.Core` 是否存在决定引用模式：

- **项目模式（完整工作区默认）**：`Scorpio.ObjectExtending` 通过 `ProjectReference` 引用 `../Scorpio.Core/src/Scorpio/Scorpio.csproj`（实际由 `ScorpioCoreProject` 指向该工程）；修改 Core 或本库后重新构建即可，无需先发 NuGet。
- **NuGet 包模式（独立 checkout）**：通过 `PackageReference` 使用 `Scorpio`，版本取 `versions.props` 的 `ScorpioNuGetVersion=0.1.5`。可用 `-p:UseLocalProjectReferences=false` 强制包模式，或 `-p:UseLocalProjectReferences=true` 强制项目模式。

CI 将公开的 `Scorpio.Core v0.1.5` 浅克隆到仓库父目录，因此云端构建使用项目模式；升级 Core 时要同步 `versions.props` 中依赖固定值、`.github/workflows/ci.yml` 的 tag 和步骤名。

## 版本号

`versions.props` 是唯一版本来源，`Scorpio.ObjectExtending` 包版本独立于 Core 版本：

| 项 | 当前值或规则 |
| --- | --- |
| `ScorpioObjectExtendingVersionPrefix` | `0.1.0` |
| `ScorpioObjectExtendingVersionSuffix` | `preview.1` |
| 提交的包版本 | `0.1.0-preview.1` |
| `dev` 非 PR 每日构建 | 追加 `-dev.<GITHUB_RUN_NUMBER>` |
| `AssemblyVersion` | `0.1.0.0` |
| `FileVersion` | CI 使用计算后的构建号；本地使用已提交值 |
| 依赖固定版本 | `Scorpio` NuGet `0.1.5` |

发布预览/正式版只改版本字段，不需要改 csproj；Cake 的 Build 和 Package 把计算后的版本后缀与构建号作为 MSBuild 属性传入。tag 构建使用已提交后缀；`dev` 非 PR 构建在已提交后缀后追加 `-dev.<GITHUB_RUN_NUMBER>`。把后缀留空可生成正式版。`ScorpioNuGetVersion` 是外部依赖钉住值，不随本库或每日构建号漂移。

## 测试、覆盖率与 SonarCloud

- 测试项目位于 `test/Scorpio.ObjectExtending.Tests`；`coverlet.runsettings` 使用 XPlat Code Coverage 输出 OpenCover，仅包含 `[Scorpio.ObjectExtending]*`，排除测试、生成代码和外部源码。
- `Test` 把结果写入 `TestResults/**/coverage.opencover.xml`；ReportGenerator 合并后用 `-assemblyfilters:+Scorpio.ObjectExtending` 只展示本仓库产品程序集，输出 `.coverreports/index.html`。任一测试失败、没有 OpenCover 报告或报告生成失败都会使构建失败。
- Sonar stage 只读取环境变量 `SONAR_TOKEN`，不把令牌写入命令行或日志。扫描项目键 `project-scorpio_Scorpio.ObjectExtending`、组织 `project-scorpio`、主机 `https://sonarcloud.io`；报告路径为 `TestResults/**/coverage.opencover.xml`。
- `sonar.exclusions` 排除 `bin/obj/artifacts/TestResults/.coverreports/.dotnet/tools` 以及 CI 检出的外部 `Scorpio.Core`；`sonar.coverage.exclusions` 只排除没有 .NET 覆盖率语义的 `build.ps1`、`build.sh`、`build.cmd`。**不排除本库产品源码，也不降低质量门禁阈值。**
- 对 PR 传入 pull request key/branch/base；对非 PR 非 `main` 传入 `sonar.branch.name`；`main` 推送作为主分支分析。没有令牌时回退 Build + Test 并成功结束。

## GitHub Actions

工作流是 `.github/workflows/ci.yml`。推送 `main`、`dev`、`v*` tag，创建面向 `main`/`dev` 的 PR，或手动 `workflow_dispatch` 时触发。单个 `build` job 运行于 `windows-latest`，上限 45 分钟，权限只有 `contents: read`。

1. `actions/checkout@v7`，`fetch-depth: 0`。
2. `actions/setup-dotnet@v6` 安装 .NET SDK `10.0.100`。
3. 若父目录没有 Core 项目，浅克隆 `https://github.com/project-scorpio/Scorpio.Core.git` 的 `v0.1.5` tag 到 `../Scorpio.Core`；克隆失败立即失败。
4. 运行 `./build.ps1`（CI 默认 Release）。向脚本传递 `SONAR_TOKEN`、`NUGET_API_KEY`、`NUGET_SOURCE`、`NUGET_SYMBOL_SOURCE` 环境变量；空缺的令牌使 Sonar 回退，不会在日志泄漏值。
5. `if: always()` 上传 `TestResults/**` 与 `.coverreports/**`（含隐藏目录）为 `test-results-<run_number>-<run_attempt>`，并尝试上传 `artifacts/*.nupkg`、`.snupkg` 为 `packages-...`；没有文件时忽略，保留 14 天。

| 触发 | 配置 | 行为 |
| --- | --- | --- |
| 本地 | Debug，可显式指定 Release | Clean → Build → Test → ReportGenerator；默认跳过 Sonar/Package/Publish |
| PR | Release | 测试/报告与 Sonar 扫描，不打包不发布 |
| `main` push / 手动在 main | Release | 测试/报告与 Sonar 扫描，不打包不发布 |
| `dev` 非 PR push / 在 dev 手动 | Release，追加 `-dev.<run_number>` | Sonar（有令牌）→ Package → Publish |
| `v*` tag | Release，使用提交版本后缀 | Sonar（有令牌）→ Package → Publish |
| 其他分支 | Release | 测试/报告，不打包不发布 |

### Secrets

在仓库或组织的 `Settings → Secrets and variables → Actions` 配置，不提交到仓库：

| Secret | 必要性 | 说明 |
| --- | --- | --- |
| `SONAR_TOKEN` | 可选 | 配置后执行真实 SonarCloud 扫描；未配置时 Sonar 阶段回退 Build + Test。可由组织级 secret 提供 |
| `NUGET_API_KEY` | 发布时必需 | 目标 NuGet 源的 API Key；缺少时 Publish 明确失败 |
| `NUGET_SOURCE` | 可选 | 发布源；真正向公共源发布前必须由维护者确认目标 |
| `NUGET_SYMBOL_SOURCE` | 可选 | 符号包源；未配置沿用 `NUGET_SOURCE` |

Publish 使用 `dotnet nuget push <package> --source <source> --api-key <hidden> --skip-duplicate`，先普通包后符号包，日志中的密钥做掩码。本地目录源不保存 `.snupkg`，不能替代真实源推送验证。

## 当前交付与发布前检查

- 已完成源码、206 个单元测试、Cake 构建脚本、覆盖率配置、GitHub Actions 和文档；官方本地入口已执行，Debug Build/Test、OpenCover 统计及 HTML 报告通过；模拟 tag 的本地 Release 打包通过，但产物未上传。真实 GitHub Actions 构建、测试、SonarCloud 扫描与报告上传均成功；SonarCloud 确认只统计本库程序集，Coverage 100.0%，评级均为 1.0，质量门为 OK。具体提交、运行链接、产物大小与首轮门禁问题的修复见[验证记录](verification.md)。
- 未创建正式发布标签，未向公共 NuGet 源上传预览包；未修改旧 `scorpio` 或既有新项目。
- 发布前：核对 `versions.props` 与依赖固定值 → 本地默认构建/覆盖率 → 预览分支或 PR 确认真实 CI、Sonar 门禁及仅统计自有源码 → 确认发布源与凭据 → 由维护者推送 `dev` 或创建 tag 触发 Package/Publish → 核验包版本、依赖声明和独立消费安装。
