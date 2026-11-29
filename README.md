# Not Defteri

Başlık ve içerikten oluşan kişisel notları yerel bir JSON dosyasında saklayan Windows Forms uygulaması. Kayıtlı notlar uygulama yeniden açıldığında otomatik yüklenir.

## Teknolojiler

C# 12, .NET 8, Windows Forms, System.IO ve System.Text.Json. Harici NuGet paketi gerektirmez.

## Kurulum ve çalıştırma

Windows 10 (22H2) veya Windows 11 ve .NET 8 SDK gerekir. Visual Studio 2022 kullanıyorsanız **.NET masaüstü geliştirme** iş yükünü kurun, `NotepadApp.csproj` dosyasını açın ve F5 tuşuna basın. Terminalden çalıştırmak için proje klasöründe şu komutu kullanın.

```powershell
dotnet run --project .\NotepadApp.csproj
```

## Temel özellikler

1. **Yeni Not** ile bir başlık ve içerik yazın, ardından **Kaydet** düğmesine basın. Kaydedilen not listede görünür.
2. Bir notu seçerek düzenleyin. **Kaydet** oluşturma tarihini korur ve düzenleme tarihini günceller. **Sil** işlemi için onay istenir.
3. **TXT Dışa Aktar** ile editördeki başlığı ve içeriği bir metin dosyasına yazın.
4. Uygulamayı kapatıp açarak notların geri yüklendiğini kontrol edin. Açık oturumda **Dosya → Dosyadan Yenile** komutu da kullanılabilir.

Kısayollar arasında yeni not için **Ctrl+N**, kaydetmek için **Ctrl+S**, yeniden yüklemek için **Ctrl+R** ve dışa aktarmak için **Ctrl+E** bulunur.

## Ekran görüntüleri

Windows ekran görüntüleri daha sonra eklenecek. Çekim için iki senaryo hazır: kayıtlı bir not açıkken liste ve düzenleme paneli, ayrıca bir not TXT olarak dışa aktarılırken kaydetme penceresi.

## Bilinen sınırlamalar ve geliştirme notları

- `Note.cs` notun kimliğini, metnini ve tarihlerini tanımlar. `NoteStore.cs` not koleksiyonunu JSON olarak okur ve yazar.
- Dosya `%LOCALAPPDATA%\YMH219-NotepadApp\notes.json` konumundadır. Dosya yoksa uygulama boş listeyle açılır. Bozuk veya okunamayan dosya için hata gösterilir ve yeniden yükleme başarılı olana kadar JSON kaydetme engellenir.
- Not içeriği düz metin olarak tutulur. Notlarda yapılan değişiklikler **Kaydet** ile diske yazılır ve kaydedilmemiş değişiklikler için onay sorulur. Aynı veri dosyasını tek uygulama penceresinden düzenleyin.

## Öğrenci

Ercüment GÜR · 220542007
