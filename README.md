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

SMTP məlumatını yazıb API-ni yenidən işə sal (server STARTTLS dəstəkləməlidir, susmaya görə port 587):

```powershell
dotnet user-secrets set "Smtp:Host" "<smtp serveri>" --project src/Liber.Api
dotnet user-secrets set "Smtp:UserName" "<istifadəçi adı>" --project src/Liber.Api
dotnet user-secrets set "Smtp:Password" "<şifrə>" --project src/Liber.Api
dotnet user-secrets set "Smtp:From" "<göndərən ünvan>" --project src/Liber.Api
```

## Nümunə məlumat

Baza boşdursa, API ilk dəfə işə düşəndə 30 kitab, 21 müəllif və 9 kateqoriya əlavə edir. Əsərlər və müəlliflər gerçəkdir, üz qabıqları proqramla çəkilir. PDF faylları kitabın mətni deyil, yalnız sınaq üçün qısa nümunədir. Endirmə sayları da nümunədir.

Nümunə məlumat yalnız `Development` mühitində yaranır. Söndürmək üçün `src/Liber.Api/appsettings.Development.json` faylında `Seed:SampleData` dəyərini `false` et.

## Testlər

```powershell
dotnet test
```

İnteqrasiya testləri `localhost` SQL Server-də müvəqqəti baza yaradır və sonda silir. Başqa server üçün `LIBER_TEST_SQL` mühit dəyişənini təyin et.
