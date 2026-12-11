# LabelStudio

标签设计与打印桌面工具：标签排版、Excel 数据绑定、预览、批量导出与打印。

- 框架：**.NET Framework 4.8 + WPF**
- 架构：**MVVM + Clean Architecture**
- 项目地址：`github.com/KaryoYou/LabelStudio`
- 作者：**KaryoYou**

UI 以 `Overview` 作为主窗体，通过菜单路由进入「标签设计」和「标签打印」两个业务页面。

## 界面预览

主界面：

![LabelStudio 主界面](docs/images/ui-overview.png)

标签设计：

![标签设计](docs/images/ui-designer.png)

标签打印：

![标签打印](docs/images/ui-print.png)

## 效果预览

单张标签预览：

![单张标签预览](docs/images/label-preview.png)

A4 横向整页排版（每页 3 列 × 4 行，共 12 个标签）：

![A4 整页排版](docs/images/sheet-a4.png)

## 项目结构

```
src/
  LabelStudio.Domain          领域模型、占位符规则、内置模板
  LabelStudio.Application     用例服务与基础设施接口
  LabelStudio.Infrastructure  Excel、JSON、ZXing、GDI 渲染与打印
  LabelStudio.Wpf             Overview 主窗体、MVVM、导航与交互
tests/
  LabelStudio.SmokeTests      服务层冒烟测试（模板 / Excel / 渲染 / 导出 / 排版）
samples/                      示例模板与示例 Excel
```

依赖方向：`Domain ← Application ← Infrastructure ← Wpf`，业务规则不反向依赖 UI。

## 功能

- 菜单路由的 Overview 主窗体：首页、标签设计、标签打印。
- 画布支持选择、拖拽、缩放手柄、网格吸附、滚轮缩放、右键/中键平移与对齐操作。
- 元素类型：文本、二维码、一维条码、图片；支持图层顺序与属性编辑。
- 占位符：`{字段名}` 绑定 Excel 列，`{当前日期:yyyy-MM-dd}` 输出日期。
- Excel：支持 `.xlsx`、`.xls`、`.xlsm`，优先计算公式，失败时回退缓存值。
- 打印：打印机 / 纸张 / 方向 / 份数设置，首张标签预览、排版模拟、打印预览与直接打印。
- 导出：按模板 DPI（默认 300）批量导出 PNG。
- 模板：JSON 保存与加载，兼容旧版 `ComfortAuxiliaryTool...LabelDesigner` 模板。
- 命令行启动：`LabelStudio.exe 模板.json 数据.xlsx` 可直接载入模板和数据。
- 默认模板：启动时读取 `samples/示例标签模板.json`（构建时复制到输出目录 `Templates/`），读取失败才回退到代码内置模板。

## 构建与运行

环境：Windows + Visual Studio 2022（.NET 桌面开发工作负载）或 .NET SDK，需安装 .NET Framework 4.8 Targeting Pack。

```powershell
dotnet build LabelStudio.slnx
src\LabelStudio.Wpf\bin\Debug\net48\LabelStudio.exe
```

依赖使用仓库内 `packages/`：Newtonsoft.Json 13.0.4、NPOI 2.4.1、ZXing.Net 0.16.11、SharpZipLib 1.0.0。

## 冒烟测试

```powershell
dotnet run --project tests\LabelStudio.SmokeTests\LabelStudio.SmokeTests.csproj
```

覆盖旧版模板加载、模板保存往返、Excel 读取、占位符解析、预览渲染、批量导出和打印排版摘要。

## 使用流程

1. 在「标签设计」中新建或打开模板，插入文本、二维码、条码、图片并绑定 `{字段}`。
2. 加载 Excel 预览首行数据，确认占位符与版式。
3. 在「标签打印」中选择模板、数据和打印机参数，预览排版后直接打印或导出 PNG。

## 打印提示

- 标签纸建议在 Windows 打印机首选项中先建立与标签一致的自定义纸张。
- 纸张选择「(不改变模板尺寸)」时，按当前模板尺寸排版；跨打印机使用前请确认纸张名称可用。
- 旧模板中的打印机名称在本机不存在时，会显示为「（当前不可用）」，可重新选择本机打印机。

## 许可证

本项目采用 [MIT License](LICENSE) 开源。

参与贡献前请阅读 [贡献指南](CONTRIBUTING.md) 与
[行为准则](CODE_OF_CONDUCT.md)。
