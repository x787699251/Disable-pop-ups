# Disable pop-ups

[中文](README.md) · [English](README.en.md)

一个用于禁用 Adobe 相关弹窗的 Windows 工具。

## 软件截图

### 主窗口

![主窗口](docs/main-window.png)

### 高级功能

![高级功能](docs/advanced-settings.png)

## 下载

- [下载 Disable pop-ups.exe](./Disable%20pop-ups.exe)
- [前往 Releases 下载](https://github.com/x787699251/Disable-pop-ups/releases)
- SHA-256: A484CE0B606C8E1DF2A71B92FF0DCB0CF4810A2099200F9EE2B0E10F681E6D25

## 使用方法

1. 下载并运行 `Disable pop-ups.exe`。
2. 主窗口显示“拦截未开启”时，点击“启用拦截”开始工作。
3. 默认关键词为 `adobe`，匹配不区分大小写。点击“高级功能”可以管理关键词。
4. 在“新域名关键词”输入框中填写域名或关键词，点击“添加”。多个关键词可以用逗号分隔，也可以直接粘贴多行文本。
5. 在“匹配测试”中输入域名，可以在本机检查是否命中当前列表。该测试不会连接输入的域名。
6. 需要移除自定义关键词时，在列表中选中后点击“删除选中”。
7. 点击“保存”。界面提示保存内容将在下次启用时生效。
8. 需要停止时，回到主窗口点击“关闭拦截”。

## 程序信息

- 平台：Windows
- 文件版本：2.0.0.0
- 文件元数据名称：`adobe禁止弹窗`
- 原始文件名：`adobe禁止弹窗.exe`

## 安全提示

请仅从可信来源下载和运行程序。运行前可以使用上面的 SHA-256 值校验文件是否完整。该仓库提供的是编译后的可执行文件，未包含源代码，也未对源代码或运行效果进行独立审计。

[切换到英文说明](README.en.md)

## 源码

仓库中的 [`src/reconstructed/`](src/reconstructed/) 是从 .NET EXE 反编译得到的 C# 重建源码，不是原始项目源码。使用前请先人工复核并测试。
