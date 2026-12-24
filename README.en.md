# Disable pop-ups

[中文](README.md) · [English](README.en.md)

A Windows utility for disabling Adobe-related pop-ups.

## Screenshots

### Main window

![Main window](docs/main-window.png)

### Advanced features

![Advanced features](docs/advanced-settings.png)

## Download

- [Download Disable pop-ups.exe](./Disable%20pop-ups.exe)
- [Download from Releases](https://github.com/x787699251/Disable-pop-ups/releases)
- SHA-256: A484CE0B606C8E1DF2A71B92FF0DCB0CF4810A2099200F9EE2B0E10F681E6D25

## How to use

1. Download and run `Disable pop-ups.exe`.
2. When the main window shows “拦截未开启” (blocking off), click “启用拦截” (Enable blocking) to start.
3. The default keyword is `adobe`, and matching is case-insensitive. Click “高级功能” (Advanced features) to manage keywords.
4. Enter a domain or keyword in “新域名关键词” (New domain keyword), then click “添加” (Add). Separate multiple keywords with commas or paste them on separate lines.
5. Enter a domain under “匹配测试” (Match test) to check locally whether it matches the current list. The test does not connect to the entered domain.
6. To remove a custom keyword, select it in the list and click “删除选中” (Delete selected).
7. Click “保存” (Save). The interface indicates that saved changes take effect the next time blocking is enabled.
8. To stop the tool, return to the main window and click “关闭拦截” (Disable blocking).

## Program information

- Platform: Windows
- File version: 2.0.0.0
- Product metadata name: `adobe禁止弹窗`
- Original filename: `adobe禁止弹窗.exe`

## Security notice

Download and run the program only from a trusted source. You can use the SHA-256 value above to verify file integrity. This repository provides a compiled executable only. It does not include source code, and the source code or runtime behavior has not been independently audited.

[Switch to Chinese](README.md)

## Source

[`src/reconstructed/`](src/reconstructed/) contains C# source reconstructed from the managed .NET executable. It is not the original project source and should be reviewed and tested before maintenance or rebuilding.
