# Hamage Shot Studio

Windows 10/11 (x64) ekran görüntüsü düzenleyicisi. Görsel açabilir veya yapıştırabilir, hassas alanları maskeleyebilir, şekil ve filigran ekleyebilir ve özel ölçülerde PNG kaydedebilirsin. Düzenleme cihazda yapılır; hesap gerekmez.

A local screenshot editor for Windows 10/11 (x64). Open or paste an image, mask sensitive details, add shapes and watermarks, and export a PNG at a custom size. No account required.

## Derleme / Build

On Windows x64 with .NET Framework 4.8, run from the repository root:

```powershell
powershell -NoProfile -File .\Build.ps1
```

The executable and its config file are written to `dist/`. For the built-in regression test, add `-SelfTest` (interactive Windows desktop required).

## Microsoft Store paketi / Microsoft Store package

Pass `-MakeAppx <path-to-makeappx.exe>` with the x64 MakeAppx tool from the Microsoft Windows SDK to create the unsigned Store MSIX alongside the executable. The manifest uses the existing Partner Center product identity. Do not distribute the unsigned MSIX for direct installation.

[HamageSoft](https://hamagesoft.com/) · [Privacy policy / Gizlilik politikası](https://hmahmut.github.io/hamage-software/hamage-shot-studio-privacy.html)