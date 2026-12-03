# Hamage Shot Studio

[Microsoft Store](https://apps.microsoft.com/detail/9PM4BJ6V67XF) · [HamageSoft](https://hamagesoft.com/products/hamage-shot-studio/) · [Gizlilik / Privacy](https://hmahmut.github.io/hamage-software/hamage-shot-studio-privacy.html) · [English](#english)

## Türkçe

Windows 10/11 (x64) için hesap gerektirmeyen ekran görüntüsü düzenleyici. Ekranın tamamını, etkin pencereyi veya seçtiğin alanı yakala. Görselleri kırp, açıklama ekle, bilgileri maskele ve özel ölçülerde dışa aktar. Görseller ve metin tanıma cihazda işlenir.

### 1.1’de neler var?

- **Yakalama ve düzenleme:** İsteğe bağlı genel alan yakalama kısayolu, kırpma, yakınlaştırma ve kaydırma; serbest çizim, ok, şekil, adım numarası ve filigran.
- **Metin çıkarma:** Üst araç çubuğundaki **Metin çıkar** düğmesiyle seçtiğin alanı veya tüm görseli oku. Tanınan metni düzenle ve seçili kısmı ya da tamamını kopyala.
- **Hassas veri tarama:** Windows OCR, e-posta, IBAN ve tanınan bazı API anahtarı biçimleri için maske önerir. Yalnızca onayladığın öneriler uygulanır. OCR bazı bilgileri kaçırabilir; güvenli sansür için siyah maske kullan ve çıktıyı kontrol et.
- **Dışa aktarma ve sunum:** PNG, JPG ve WebP; JPG/WebP kalite ayarı, dosya boyutu tahmini, kanvas üzerinde önizleme ve panoya kopyalama. Arka plan, gölge, yuvarlak köşe ve tarayıcı, Windows veya macOS tarzı dekoratif çerçeve seçenekleri.
- **Çalışma alanı:** Adlandırılmış ön ayarlar ve sistem/açık/koyu tema. **Görseli kaldır** çalışma alanını temizler; kaynak dosyayı silmez.

#### Ekran görüntüleri

![Düzenleyici ve üst araç çubuğu](docs/screenshots/shot-studio-tr-01-editor.png)

[Kırpma aracı](docs/screenshots/shot-studio-tr-02-crop.png) · [Yerel metin çıkarma](docs/screenshots/shot-studio-tr-03-ocr.png) · [WebP dışa aktarma önizlemesi](docs/screenshots/shot-studio-tr-04-export.png)

## English

A screenshot editor for Windows 10/11 (x64), with no account required. Capture a full screen, the active window, or a selected area. Crop images, annotate them, mask information, and export at custom dimensions. Images and text recognition are processed on the device.

### What’s new in 1.1?

- **Capture and edit:** Optional global shortcut for area capture, cropping, zoom and pan, freehand drawing, arrows, shapes, numbered steps, and watermarks.
- **Text extraction:** Choose **Extract text** in the toolbar to read a selection or the whole image. Edit the recognized text and copy all or part of it.
- **Sensitive data:** Windows OCR suggests masks for email addresses, IBANs, and some recognized API key formats. Only confirmed suggestions are applied. OCR can miss information; use a solid black mask for redaction and review the result.
- **Export and presentation:** PNG, JPG, and WebP; JPG/WebP quality settings, estimated file size, in-canvas preview, and clipboard copy. Add backgrounds, shadows, rounded corners, and decorative browser, Windows, or macOS frames.
- **Workspace:** Named presets and system/light/dark themes. **Clear image** empties the workspace without deleting the source file.

#### Screenshots

![Editor and top toolbar](docs/screenshots/shot-studio-en-01-editor.png)

[Crop tool](docs/screenshots/shot-studio-en-02-crop.png) · [Local text extraction](docs/screenshots/shot-studio-en-03-ocr.png) · [WebP export preview](docs/screenshots/shot-studio-en-04-export.png)

## Derleme / Build

Windows 10 version 2004 or later / Windows 11 (x64) and .NET Framework 4.8. Text recognition uses a Windows OCR language installed on the device.

```powershell
.\Prepare-WebP.ps1
.\Build.ps1
```

İlk komut, Google’ın sürümü sabitlenmiş libwebp 1.6.0 Windows x64 arşivini hazırlar ve hem arşiv hem de cwebp.exe için SHA-256 doğrular. Daha önce indirdiğin aynı arşivi çevrimdışı kullanmak için `-ArchivePath` ekle.

The first command prepares Google’s pinned libwebp 1.6.0 Windows x64 archive and verifies SHA-256 for both the archive and cwebp.exe. To reuse that archived download offline, pass `-ArchivePath`. See the [upstream downloads](https://developers.google.com/speed/webp/docs/precompiled) and the [license](WebP/libwebp-LICENSE.txt) and [patent grant](WebP/libwebp-PATENTS.txt).

EXE, yapılandırma ve WebP klasörü `dist/` altında oluşturulur; birlikte sakla. Yerleşik testleri çalıştırmak için `-SelfTest` ekle. Etkileşimli Windows masaüstü ve OCR dili gerekir.

The executable, configuration, and WebP folder are written to `dist/` and should stay together. Add `-SelfTest` to run the regression tests on an interactive Windows desktop with an OCR language installed.

### Microsoft Store paketi / Microsoft Store package

Yerel imzasız MSIX paketi için Windows SDK’nın x64 MakeAppx yolunu `-MakeAppx <path-to-makeappx.exe>` ile belirt. Bu paket doğrudan kurulum için değildir.

Pass `-MakeAppx <path-to-makeappx.exe>` using x64 MakeAppx from the Windows SDK to create an unsigned local Store package. The unsigned package is not intended for direct installation.
