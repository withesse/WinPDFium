# WinPDFium

WinUI 3 + PDFium native PDF reader prototype.

Implemented MVP:

- Open a PDF file with the WinUI desktop file picker.
- Render the current page through PDFium P/Invoke.
- Navigate previous / next page.
- Zoom from 25% to 500%.
- Keep PDFium calls serialized through a shared runtime gate.

## PDFium runtime

Place the native PDFium DLL for your target platform under one of these paths before running:

```text
WinPDFium/WinPDFium/runtimes/win-x86/native/pdfium.dll
WinPDFium/WinPDFium/runtimes/win-x64/native/pdfium.dll
WinPDFium/WinPDFium/runtimes/win-arm64/native/pdfium.dll
```

The project copies the matching platform DLL to the app output as `pdfium.dll`.

## Build

```powershell
dotnet build .\WinPDFium\WinPDFium\WinPDFium.csproj -p:Platform=x64
```

The app project is configured for unpackaged local runs with the Windows App SDK bootstrapper. The packaged `.wapproj` requires Visual Studio / DesktopBridge MSBuild targets.
