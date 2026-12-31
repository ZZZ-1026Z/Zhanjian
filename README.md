# 栈间 / Zhanjian 0.1.0

**只读预览 · 免费开源 · Windows 11 x64**

适用于 Windows 11 x64 的本地工作区空间查看器。兼容 Codex 常见的日期分组目录。栈间是独立第三方工具，与 OpenAI 无隶属关系，未经其认可或赞助。名称为候选，尚未完成官方商标近似检索。

[下载预览版（GitHub Releases）](../../releases) | [English summary](#english-summary)

## 先试用

1. 解压到独立文件夹。程序为无安装器的单文件 EXE，无需管理员权限。适用 Windows 11 x64、.NET Framework 4.8 或更高版本。亚克力和云母需要 Windows 11 22621 或更新版本及系统支持。
2. 此预览版未经代码签名，Windows 可能提示未知发布者。先核对来源及独立获得的 SHA-256。无法核实就不要运行，不要关闭系统保护。包内哈希只能帮助检查内容一致性。
3. 双击 Zhanjian.exe，选「试用演示」。也可从解压目录运行 `.\Zhanjian.exe --demo`。演示只展示八条虚构数据，不访问项目目录，不保存外观变更。关闭并重新启动退出演示。
4. 查看合成界面图 [浅色](Demo-Light.png) 和 [深色](Demo-Dark.png)。截图采用程序界面的离屏渲染和纯色底，没有使用个人桌面或其他应用截图。实际材质由 Windows 合成器决定。

## 使用自己的工作区

每次启动都需手动授权。系统文档目录下的 Codex 仅为建议。可输入或粘贴其他本地绝对路径，点击「核对路径」，确认有权查看其中所有子目录后再点「确认只读扫描」。取消不会触发扫描。程序不保存根目录。

- 选择日期文件夹的上一级。例如“工作区 / 2025-03-08 / 示例项目 / work”。只统计合法日期下一级的非隐藏命名项目，首字符为点或美元符号的项目跳过。日期来自目录名称。普通文件夹同样可能符合该结构，请核对归属。
- 支持本机固定 NTFS 磁盘。拒绝盘根、用户根、常见系统及敏感路径、网络路径和已识别的本地非管理共享。检查目录所有者与链接，遇到联接、符号链接、脱机项、权限问题或过深路径会拒绝或跳过。若建议路径是联接，请直接选择已确认有权访问的真实本地目录。不要选择同步盘、共享盘或不可信目录。
- 标题栏下显示当前根目录。按 Ctrl+F 搜索目录和日期，点列头排序，F5 重新扫描当前授权目录。双击或点「项目风险预览」查看项目风险。「工作文件」「成果文件」按顶层 work、outputs 分类，「work 风险」仅预览；其他文件单独汇总。
- 显示的是可见文件逻辑长度，按 1024 换算。排除 .git，硬链接可能重复计数，压缩和稀疏文件的实际磁盘用量可能不同。统计不代表可释放空间。
- 外观支持跟随系统、浅色和深色。亚克力、云母和实色单独选择。系统限制可能导致实色回退。

## 安全与隐私边界

应用只读取项目目录元数据，无云上传、遥测、网络更新或后台清理。通过本机 WMI 查询共享目录映射用于拒绝重叠路径，查询失败时不继续扫描。查看目录名、大小、修改时间、所有者与属性，不解析文件正文、凭据、聊天、会话库或 Git 配置。不会改变 Codex 设置。正式使用时仅将主题与材质保存在当前用户的 HKCU\Software\ZhanjianPreview；点击复制路径会将路径写入系统剪贴板，系统剪贴板同步策略另行适用。

**整个版本没有文件删除、移入回收站、清空回收站、会话管理或自动清理功能。** 这是查看与评估工具，不是备份工具。需要保留的文件请先在独立位置备份并验证能恢复。实际会话关联始终未知，近期变动与锁文件只是占用线索。发现 .git 标记后统一提示未知，不运行 Git，不检查远端，不能证明工作树干净或已推送。不会把任何目录判作可安全删除。

保护措施不能穷尽本地共享、并发替换、挂载、同步软件、恶意文件系统或权限配置。只应使用可信、自有目录。更详细的测试和限制见 [验收记录](VERIFICATION.md)。

## 工程

应用源码及演示以 [MIT 许可](LICENSE) 发布，署名 ZZZ-1026Z；仅授权有权授权的原创材料，不授予商标权。[构建与依赖](DEPENDENCIES.md) 说明图标生成、依赖与测试。未完成商标清查，不能据此作无侵权保证。

## English summary

Zhanjian is an independent, unsigned, read-only Windows 11 x64 workspace viewer. It is not affiliated with, sponsored by or endorsed by OpenAI. Run `Zhanjian.exe --demo` for synthetic examples. Confirm only a trusted, personally owned local NTFS workspace. It summarizes file metadata without opening chat databases or uploading content. No deletion, automatic cleanup or Git execution is available. Session ownership, backup status and repository safety remain unknown. MIT-licensed original materials only; trademark clearance is incomplete. This is an experimental public preview, not a production cleanup tool.
