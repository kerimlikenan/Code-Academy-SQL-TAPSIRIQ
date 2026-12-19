# Tur rezervasiya sistemi

C# konsol tətbiqində tur yaratmaq, boş yerləri yoxlamaq, rezervasiya etmək və qiymətə, tarixə və statusa görə axtarış aparmaq olur.

## İşə salmaq

Windows, .NET 10 SDK və SQL Server Express LocalDB lazımdır. SSMS quraşdırmaq məcburi deyil.

1. Visual Studio-da `ConsoleApp1/TourApp.slnx` faylını açın.
2. NuGet paketlərinin bərpasını gözləyin.
3. `4. Presentation` layihəsini başlanğıc layihəsi seçib F5 basın.

Terminaldan işə salmaq üçün repozitoriyanın əsas qovluğunda bu əmri işlədin.

```powershell
dotnet run --project "ConsoleApp1/4. Presentation/4. Presentation.csproj"
```

İlk açılışda tətbiq `(localdb)\MSSQLLocalDB` üzərində `TourApp` bazasını yaradır. Eyni adlı baza varsa, mövcud bazadan istifadə edir.

## İlk sınaq

1. **Admin qeydiyyatı** ilə hesab yaradın və daxil olun. Tədris layihəsi olduğu üçün admin qeydiyyatı açıqdır.
2. **Turlar** bölməsində gələcək tarixə 10 yerlik tur yaradın. İstiqamətə məsələn, Qəbələ yazın.
3. **Rezervasiyalar** bölməsində **Yer ayır** seçin. Turun ID-sini yazın. Öz adınızı saxlamaq üçün Enter basın və 3 yer seçin.
4. **Turlar** bölməsində **Boş yerlər** seçin. 7 boş yer görünməlidir. Rezervasiyanı ləğv etdikdə 10 yer yenidən boş olur.

Adi istifadəçi yalnız öz rezervasiyalarını idarə edə bilir. Aktiv rezervasiya varsa, turun tarixi və istiqaməti dəyişdirilə bilməz. Qiymət dəyişəndə əvvəl alınmış yerlərin qiyməti saxlanılır, əlavə yerlər cari qiymətlə hesablanır.
