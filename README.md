# OnlineLibrary

**Liber**: PDF kitabların oxunduğu, endirildiyi və istifadəçilər tərəfindən paylaşıldığı onlayn kitabxana.

Baza modeli, qaydalar və mərhələlər: [docs/PLAN.md](docs/PLAN.md)

## Texnologiyalar

- **Backend:** .NET 10, ASP.NET Core Web API, EF Core, MSSQL, ASP.NET Identity + JWT, Scalar
- **Frontend:** React, TypeScript, Vite, React Router, react-i18next, Framer Motion, PDF.js
- **Arxitektura:** Onion (Domain, Application, Infrastructure, Api)

## İlk qurulum

Lazımdır: .NET 10 SDK, Node.js 22+, SQL Server (`localhost`).

Sirlər koda yazılmır, `user-secrets`-də saxlanır:

```powershell
dotnet user-secrets set "Jwt:Key" "<ən azı 32 simvolluq təsadüfi mətn>" --project src/Liber.Api
dotnet user-secrets set "Seed:AdminEmail" "<admin emaili>" --project src/Liber.Api
dotnet user-secrets set "Seed:AdminPassword" "<ən azı 8 simvol, hərf və rəqəm>" --project src/Liber.Api
npm install --prefix client
```

## İşə salma

İki ayrı terminalda:

```powershell
dotnet run --project src/Liber.Api
```

```powershell
npm run dev --prefix client
```

| Ünvan | Nə var |
| :--- | :--- |
| http://localhost:5173 | Sayt |
| http://localhost:5210/scalar | API sənədi |

Baza, rollar və ilk admin API işə düşəndə yaradılır. SMTP qurulmayıbsa, emaillər `src/Liber.Api/App_Data/emails` qovluğuna HTML fayl kimi yazılır.

### Real email göndərmək

Məlumat yalnız `user-secrets`-də qalır, koda və git-ə düşmür. Aşağıdakı nümunə Gmail üçündür.

1. Google hesabında iki addımlı girişi aç və https://myaccount.google.com/apppasswords səhifəsində tətbiq şifrəsi yarat. Hesabın öz şifrəsi işləmir.
2. Məlumatı layihənin qovluğunda yaz. Ünvan və şifrə əmrin içində deyil, sual çıxanda yazılır:

```powershell
dotnet user-secrets set "Smtp:Host" "smtp.gmail.com" --project src/Liber.Api
dotnet user-secrets set "Smtp:UserName" (Read-Host "Gmail ünvanı") --project src/Liber.Api
dotnet user-secrets set "Smtp:From" (Read-Host "Göndərən ünvan (eyni Gmail)") --project src/Liber.Api
dotnet user-secrets set "Smtp:Password" (Read-Host "Tətbiq şifrəsi, boşluqsuz") --project src/Liber.Api
```

3. API-ni yenidən işə sal.
4. Saytda aça bildiyin real ünvanla qeydiyyatdan keç, çıxış et və «Şifrəni unutdum» səhifəsində həmin ünvanı yaz.
5. Məktub bir dəqiqə ərzində gəlməlidir (Spam qovluğuna da bax). Linklə yeni şifrə təyin et və onunla daxil ol.

Məktub gəlmirsə, API-nin pəncərəsində `Email could not be sent` sətrinə bax: `AuthenticationException` şifrənin səhv olduğunu, `SocketException` serverə qoşulmağın mümkün olmadığını bildirir. Göndərilməyən məktub 10 saniyə, 1 dəqiqə və 10 dəqiqə sonra yenidən göndərilir. API bu vaxt dayansa, növbədəki məktublar itir.

Başqa provayder üçün `Smtp:Host` və `Smtp:Port` dəyərini dəyiş: 587 (STARTTLS, susmaya görə) və ya 465 (TLS). Real göndərişi söndürmək üçün `Smtp:Host` dəyərini sil: `dotnet user-secrets remove "Smtp:Host" --project src/Liber.Api`.

## Nümunə məlumat

Baza boşdursa, API ilk dəfə işə düşəndə 30 kitab, 21 müəllif və 9 kateqoriya əlavə edir. Əsərlər və müəlliflər gerçəkdir, üz qabıqları proqramla çəkilir. PDF faylları kitabın mətni deyil, yalnız sınaq üçün qısa nümunədir. Endirmə sayları da nümunədir.

Nümunə məlumat yalnız `Development` mühitində yaranır. Söndürmək üçün `src/Liber.Api/appsettings.Development.json` faylında `Seed:SampleData` dəyərini `false` et.

## Testlər

```powershell
dotnet test
```

İnteqrasiya testləri `localhost` SQL Server-də müvəqqəti baza yaradır və sonda silir. Başqa server üçün `LIBER_TEST_SQL` mühit dəyişənini təyin et.

### Brauzer testləri

Qeydiyyat, giriş, axtarış, oxuma, yükləmə, təsdiq və rədd Playwright ilə yoxlanır. Kompüterdə Google Chrome olmalıdır.

```powershell
npm run test:e2e --prefix client
```

Testlər API-ni və saytı ayrıca portlarda (5310 və 5273) və ayrıca `LiberE2E` bazası ilə özü işə salır, sonda bazanı silir. İşləyən API-yə və `LiberDb` bazasına toxunmur.

### GitHub Actions

`main` budağına hər push-da və hər pull request-də [ci.yml](.github/workflows/ci.yml) üç işi paralel görür: backend build və testlər, frontend lint və build, brauzer testləri. Baza kimi SQL Server LocalDB istifadə olunur, heç bir sirr lazım deyil.
