# 贡献指南

感谢你愿意参与 LabelStudio。提交代码或建议前，请先看一遍下面的约定。

## 环境要求

- Windows 10 / 11
- .NET Framework 4.8
- Visual Studio 2022（含 .NET 桌面开发工作负载）或对应版本的 MSBuild
- 验证打印相关改动时建议连接真实打印机

## 构建与验证

使用 Visual Studio 打开 `LabelStudio.slnx` 直接生成，或在仓库根目录执行：

```powershell
& "C:\Program Files\Microsoft Visual Studio\18\Professional\MSBuild\Current\Bin\MSBuild.exe" LabelStudio.slnx -t:Restore,Build
```

构建完成后运行服务层冒烟测试：

```powershell
.\tests\LabelStudio.SmokeTests\bin\Debug\net48\LabelStudio.SmokeTests.exe
```

测试会覆盖模板读写、Excel 读取、占位符解析、渲染预览、批量导出、打印排版与打印机检查。提交前请确保全部通过。

## 代码约定

- 分层依赖方向为 `Domain ← Application ← Infrastructure ← Wpf`，业务规则不要反向依赖界面。
- 保持现有代码风格：文件级 `using`、`sealed` 服务类、简洁命名，不为小改动重排文件。
- 新增打印或排版逻辑时，优先复用 `LabelSheetLayout`，避免各处重复计算列数与行数。
- 修改模板 JSON 结构时，必须保证旧模板仍能加载（兼容映射见 `JsonLabelTemplateRepository`）。

## 提交与合并请求

1. 从 `main` 拉出功能分支，例如 `feature/paper-layout`。
2. 提交信息用一句中文说明做了什么，必要时补充原因。
3. 推送前确认构建与冒烟测试通过，工作区没有无关改动。
4. 提交合并请求时说明改动目的、影响范围和验证方式；涉及界面变化请附截图。

## 问题反馈

请使用仓库的 Issue 模板提交缺陷或功能建议，并尽量提供：

- 复现步骤与期望结果
- Windows 版本、程序版本或提交号
- 涉及的打印机与纸张设置
- 相关截图或错误提示

## 许可证

本项目采用 [MIT License](LICENSE)。提交贡献即表示同意以该许可证发布你的改动。
