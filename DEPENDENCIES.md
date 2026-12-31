# 依赖、来源与构建

## 运行时及素材

- 独立 C# / WPF 项目，界面、材质与图标生成逻辑从自用版中选取后整理。扫描和预览逻辑独立编写。未引入外部项目源码或品牌标识。发布署名为 ZZZ-1026Z。许可仅涵盖有权授权的原创材料。
- 玻璃片图标由 draw_icon.py 在本地按几何形状、渐变和透明度计算，生成 app.ico 与 mark.png。含 16 至 256 像素的 17 个图标尺寸。未包含第三方图标库或字体文件。不要把本说明当作图形商标近似检索结果。
- 使用目标机已有 Windows 11、.NET Framework WPF、System.Management / WMI、DWM、Kernel32、注册表、Microsoft YaHei UI、Segoe UI、Segoe MDL2 Assets 等系统组件。仅按系统安装版本调用，未打包字体、Windows DLL 或运行时。系统组件适用各自条款。
- 参考 [OpenAI 品牌规范](https://openai.com/brand/) 区分兼容性说明和独立产品身份。仅参考 [CleanMyCodex](https://github.com/FinnaXxx/CleanMyCodex) 与 [TraceTidy](https://github.com/Mrjie2007/TraceTidy) 公开介绍中的只读分析、预先评估和备份思路。未从这两个仓库复制代码、图标、界面截图或文案。未捆绑其软件。若日后采用第三方材料，需重新核对相应版本、作者、许可证与 NOTICE 要求。
- [MIT 许可](LICENSE) 允许他人商业使用及再分发，免费分享不限制下游用途。许可不授予商标权。

## 本地构建

在源码目录使用 Windows x64 PowerShell 7，示例以 7.7.0 为准。build.ps1 使用随 PowerShell 安装的 Microsoft.CodeAnalysis.CSharp / Roslyn 5.9.0.0 及本机 .NET Framework 4.8 系列引用。PowerShell、Roslyn 使用 MIT 许可，未随本包分发。无需联网还原包。

```powershell
$dest = New-Item -ItemType Directory -Path .\local-build
pwsh -NoProfile -File .\build.ps1 -Destination $dest.FullName
Get-FileHash .\local-build\Zhanjian.exe -Algorithm SHA256
```

不传 Destination 时会写入脚本所在目录的 Zhanjian.exe。构建脚本不签名，不生成 PDB。复现时保留文件编码和换行符，使用相同编译器及框架版本。若组织执行策略不允许脚本，请遵守本机策略。

图标已包含，正常编译无需 Python。要重新生成，请先复制 draw_icon.py 到独立目录，再运行 `python draw_icon.py`。脚本会覆盖同目录的 app.ico 与 mark.png。验证使用 Python 3.12.16（PSF）、NumPy 2.3.5（BSD-3-Clause）、Pillow 13.0.0（HPND 系列许可）。不分发解释器或这些库。

## 合成测试

测试额外需要本机 Git for Windows（验证使用 2.56.0，GPL-2.0，未打包）。从可信环境运行，选择已存在、本人拥有、无联接、非系统和非 AppData 的本地 NTFS 测试父目录。测试需要能在新建临时子文件夹中设置访问控制和目录联接。不要使用真实项目作为测试件。

```powershell
pwsh -NoProfile -File .\test.ps1 -Parent (Resolve-Path .\local-build).Path
```

脚本在父目录下新建随机测试目录和无远端的虚构仓库。Git 仅用于准备并验证合成样本。拒绝列举权限仅施加于新建测试子目录，随后还原。保留合成目录和截图供复核，不自动删除。测试构建使用独立入口，替换本机共享枚举为模拟列表；正式构建不编译 tests.cs。仅实际应用的演示参数为 --demo。
