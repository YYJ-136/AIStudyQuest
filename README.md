# AI 学习闯关与个性化错题分析系统

基于 C#、.NET 10 WinForms 和 SQLite 的 Windows x64 单用户桌面应用。程序只在点击“生成候选题”时请求配置的 AI 服务。题库、讲义、笔记、计时、判分、复习和统计都可以离线使用。

![演示档案首页](docs/images/home.png)

## 先运行

1. 将整个提交包解压到可写目录，例如桌面上的项目文件夹。请先解压，避免压缩软件把数据库放到临时目录。
2. 双击 `release/AIStudyQuest.exe` 即可从零开始。发布版包含 .NET 10 桌面运行时与 SQLite，无需安装数据库服务器。
3. 答辩可直接双击 `release/答辩演示.cmd`。左下角显示“演示数据库”。首次启动会按当天日期模拟最近 7 天的 8 场练习，累计 70 次作答。此后继续保留在 demo.db 中。
4. 如果需要重置演示，先关掉程序，再运行 `release/重建演示.cmd`。原 demo.db 会被改名留档，正式库不会被改动。

建议 Windows 10/11 x64、1366 × 768 或更高分辨率。首次运行会解压原生组件，稍等片刻即可。移动程序时也请带上同目录的学习数据库。

## 页面与操作

| 页面 | 可以做什么 |
| --- | --- |
| 学习首页 | 查看等级、本级 XP、连续及累计天数、答题总数、正确率、学习时长、待复习题数、7 日趋势与推荐任务 |
| 题库管理 | 维护单选题，自定义知识点，按关键词、知识点和难度筛选，查看解析，阅读讲义，保存笔记，导入或导出 JSON |
| 闯关答题 | 默认 10 题，每题 30 秒。可选 1～100 题、每题 10～300 秒。普通闯关和错题重练均可一键选择 30 秒、1 分钟、2 分钟、5 分钟，支持回看、超时、提前交卷及逐题复盘 |
| 我的错题 | 查看累计错次、最近错误与复习时间、优先级明细，按分类复习或只练选中题，手动切换掌握状态 |
| 学习报告 | 查看 14 日趋势、题库覆盖、知识点正确率、最近 300 条作答和四项成就。可调整昵称、目标、优先知识点、水平、每天可用分钟数并备份 |
| AI 出题 | 选择知识点、笔记、难度和题量。候选题可修改、逐题勾选或全选，复核后确认入库。断网时可加载本地样例及 JSON |

题库初始包含 **30 道题、5 份讲义**。C# 基础、面向对象、集合与 LINQ、WinForms、SQLite 各 6 题，每档难度各 2 题。初始题目来自 [questions.json](AIStudyQuest/Assets/questions.json)。编辑该文件只影响重新构建后新建的数据库。已有库请使用界面维护。

## AI 服务与数据范围

“AI 出题 → 接口设置”支持 Chat Completions 和 Responses 两种协议，使用 Bearer 鉴权。填写供应商提供的 HTTPS 基础地址（例如鸿运 AI 截图中以 `/v1` 结尾的线路），选择密钥分组支持的协议，再填写该分组可用的模型 API ID 和 API Key。如果平台的配置示例写着 `wire_api = "responses"`，请选择 **Responses**。也可填写以 `/v1/chat/completions` 或 `/v1/responses` 结尾的完整接口地址，让程序按路径判断协议。基础地址在“按地址判断”模式下默认走 Chat Completions。如果收到网页，请核对所填地址和协议，必要时换用平台提供的另一条线路。

本机回环地址也可使用 HTTP。设置在本次程序运行期间生效。需要保留时，可在自己的 Windows 用户环境变量中配置下列各项，重启应用后生效。

| 名称 | 内容 |
| --- | --- |
| AISTUDY_API_URL | API 基础地址或完整接口地址 |
| AISTUDY_API_PROTOCOL | 可选，填写 `responses` 或 `chat`。省略时按地址判断 |
| AISTUDY_MODEL | 已开通的模型标识 |
| AISTUDY_API_KEY | 个人访问密钥，请勿填入源码或打包提交 |

使用前请确认服务商与计费方式。点击生成时会发送知识点、所填笔记、难度、题量和命题要求。程序不会自动上传数据库、昵称或作答历史。设置缺失时生成按钮不可用。无密钥可以点击“离线样例”，通过三道本地候选题演示校验、编辑和选择入库。个性化建议按本地答题数据计算。

候选区底部的“全选”会勾选通过校验的题目，并提示跳过的问题题数。全选后同一按钮可“取消全选”。提交前可再次逐题调整，只有点击“确认入库”并确认后才会写入题库。

## 源码与构建

用支持 .NET 10 和 Windows 桌面开发的 Visual Studio 打开 [AIStudyQuest.sln](AIStudyQuest.sln)，将 **AIStudyQuest** 设为启动项目，按 F5 运行。界面全部由 C# 创建，页面类位于 Forms 文件夹。也可以在项目根目录打开 PowerShell。

```powershell
dotnet build AIStudyQuest.sln -c Release
dotnet run --project AIStudyQuest -c Release
dotnet run --project AIStudyQuest -c Release -- --demo
```

首次在线构建通过 NuGet 还原 Microsoft.Data.Sqlite 10.0.12 等依赖。提交包的 packages/offline 也包含普通开发构建所需的 NuGet 包。已安装 Windows x64 .NET 10 SDK 时，断网可执行根目录的 `离线编译.cmd`。发布单文件需要对应运行时包，缺少时请联网执行下列命令。

```powershell
dotnet publish AIStudyQuest/AIStudyQuest.csproj -c Release -p:PublishProfile=WinX64
```

可执行文件输出至 release。开发时的数据库位于对应 bin 输出目录，与 release 的数据库相互独立。无需把 study.db 放在解决方案根目录。

## 压缩提交

将解决方案、源码、测试、docs、packages、运行说明和 release 中的发布文件放到一个干净的 AIStudyQuest 文件夹。保留 release 下的 AIStudyQuest.exe、两个演示脚本和 licenses 文件夹。不要将 bin、obj、.nuget、artifacts、已有压缩包以及个人数据库、备份和日志收进去。右键干净的项目文件夹，选择“压缩为 ZIP 文件”。解压后可以用 release/AIStudyQuest.exe 验证正式启动，或用“答辩演示.cmd”验证演示模式。

## 文档入口

- [使用与答辩图解](docs/使用与答辩.html) 可在浏览器直接打开，含实际界面截图、答辩演示步骤和常见问题。
- [数据库与核心算法](docs/数据库与核心算法.md) 给出字段用途、事务边界、优先级、计分和推荐公式。
- [测试与验收](docs/测试与验收.md) 含复测命令、15 个验收场景及测试范围。
- [建表脚本](AIStudyQuest/Data/Schema.sql) 和 [JSON 样例](AIStudyQuest/Assets/candidates.json) 可单独查看。
- [第三方组件说明](release/licenses/NOTICE.txt) 随运行包保留。

## 数据与恢复

正式模式保存到 EXE 同目录的 study.db。已有正式库再次启动时，当天首次生成的快照保存在 backups 目录。也可以在学习报告页选择“备份数据”，另存为一个新文件。

恢复前请关闭程序，把当前 study.db 改名留档，将备份副本放回 EXE 同目录并命名为 study.db，再次启动核对学习报告。若准备全新档案，关闭程序后只需改名保留旧库，下次启动会自动建库。请不要把个人数据库、笔记、备份、日志或密钥放入提交包。
