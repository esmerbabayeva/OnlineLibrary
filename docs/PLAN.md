# Liber: baza modeli və iş planı

**Status:** Mərhələ 1–6B təsdiqlənib. Mərhələ 6C hazırdır, yoxlama gözləyir.

Liber PDF kitabların oxunduğu, endirildiyi və istifadəçilər tərəfindən paylaşıldığı onlayn kitabxanadır. Fiziki nüsxə, götürmə/qaytarma, rezervasiya, cərimə və stok anlayışı modeldə yoxdur.

---

## 1. Texniki qərarlar

| Mövzu | Qərar |
| :--- | :--- |
| Backend | .NET 10, ASP.NET Core Web API, EF Core 10, MSSQL |
| Giriş | ASP.NET Identity + JWT. Access token 15 dəqiqəlik və yalnız yaddaşda; refresh token `HttpOnly` cookie-də, hər istifadədə yenilənir |
| Arxitektura | Onion: `Domain ← Application ← Infrastructure`, `Api` ən xaricdə. Service + Repository, `Result<T>` |
| Validasiya və xətalar | FluentValidation; bütün xətalar eyni formatda (ProblemDetails + `errorCode` + `traceId`) |
| Frontend | React + TypeScript + Vite, React Router, TanStack Query, react-i18next, Framer Motion, pdf.js |
| API sənədi | Scalar (.NET-in daxili OpenAPI sənədi üzərində), ünvanlar `/api/v1/...` |
| Vaxt | Bazada UTC, ekranda Asia/Baku |
| Testlər | xUnit: qaydalar üçün unit, əsas axınlar üçün inteqrasiya testləri |
| Sirlər | JWT açarı, SMTP və ilk admin parolu `dotnet user-secrets`-də, kodda yox |

**Xəta mesajlarının tərcüməsi:** API mətn yox, sabit kod qaytarır (məs. `book.file_too_large`), frontend onu seçilmiş dildə göstərir. Beləliklə xətalar da iki dildə olur.

```
Liber/
├─ src/
│  ├─ Liber.Domain/          entity, enum, biznes qaydaları
│  ├─ Liber.Application/     servislər, DTO, validator, interfeyslər
│  ├─ Liber.Infrastructure/  EF Core, Identity, JWT, fayl yaddaşı, email
│  └─ Liber.Api/             controller, middleware, Scalar
├─ tests/                    Liber.UnitTests, Liber.IntegrationTests
├─ client/                   React tətbiqi
└─ docs/
```

---

## 2. Verilənlər bazası

Əsas entity-lərdə (`Book`, `Author`, `Category`, `Review`, `Report`, `Collection`, `BookRequest`) ümumi sahələr var: `Id` (Guid), `CreatedUtc`, `UpdatedUtc`, `IsDeleted`, `RowVersion`. Aşağıda təkrar yazılmır. `?` işarəsi sahənin boş ola biləcəyini göstərir.

```mermaid
erDiagram
    AppUser ||--o{ RefreshToken : has
    AppUser ||--o{ Book : uploads
    Category ||--o{ Book : contains
    Book ||--|{ BookAuthor : has
    Author ||--o{ BookAuthor : writes
    Book ||--o{ BookModerationLog : history
    Book ||--o{ Review : receives
    AppUser ||--o{ Review : writes
    Book ||--o{ Favorite : in
    AppUser ||--o{ Favorite : marks
    Book ||--o{ BookDownload : counted
    Book ||--o{ Report : about
    AppUser ||--o{ Report : sends
```

### 2.1 Mütləq funksiyaların cədvəlləri

**AppUser** (Identity `AspNetUsers`)

| Sahə | Tip | Qeyd |
| :--- | :--- | :--- |
| Email, PasswordHash, ... | Identity | Email unikaldır |
| FullName | nvarchar(100) | |
| AvatarKey | nvarchar(260)? | Şəklin yaddaşdakı açarı |
| PreferredLanguage | varchar(5) | `az` / `en`; emaillər bu dildə gedir |
| IsBlocked | bit | İstifadəçi silinmir, bloklanır |
| CreatedUtc | datetime2 | |

Rollar: `User`, `Manager`, `Admin`. Hər hesabın bir rolu olur. Qonaq hesabsız ziyarətçidir.

**RefreshToken:** `Id`, `UserId`, `TokenHash` (unikal), `ExpiresUtc`, `RevokedUtc?`, `ReplacedByTokenId?`. Tokenin özü yox, hash-i saxlanır.

**Category:** `NameAz`, `NameEn` (hər biri unikal), `Slug` (unikal), `Icon`, `SortOrder`.

**Author**

| Sahə | Tip | Qeyd |
| :--- | :--- | :--- |
| FullName | nvarchar(150) | |
| SearchName | nvarchar(150) | Axtarış üçün sadələşdirilmiş ad, indeksli |
| Slug | varchar(180) | Unikal |
| BioAz, BioEn | nvarchar(max)? | |
| PhotoKey | nvarchar(260)? | |
| CountryCode | char(2)? | ISO kodu; ölkə adı interfeys dilində göstərilir |
| BirthYear / BirthMonth / BirthDay | smallint? / tinyint? / tinyint? | Vəfat tarixi də eyni üç sahədir |
| IsApproved | bit | Yükləyənin təklif etdiyi yeni müəllif təsdiqə qədər `false` |

Tarix üç sahəyə bölünüb, çünki klassiklərin çoxunun yalnız ili məlumdur (Nizami Gəncəvi, 1141).

**Book**

| Sahə | Tip | Qeyd |
| :--- | :--- | :--- |
| Title | nvarchar(250) | |
| SearchTitle | nvarchar(250) | Sadələşdirilmiş ad, indeksli |
| Slug | varchar(280) | Unikal |
| Description | nvarchar(4000) | |
| CategoryId | FK → Category | Bir kitab, bir kateqoriya |
| LanguageCode | varchar(5) | `az`, `en`, `tr`, `ru`, ... |
| PublishedYear | smallint? | |
| PageCount | int | PDF-dən avtomatik oxunur |
| CoverKey | nvarchar(260) | |
| PdfKey, PdfSizeBytes | nvarchar(260), bigint | |
| PdfSha256 | char(64) | Təkrar faylı tapmaq üçün |
| UploadedById | FK → AppUser | |
| RightsConfirmedUtc | datetime2 | Paylaşma hüququ xanasının təsdiq vaxtı |
| Status | tinyint | `Pending=1`, `Approved=2`, `Rejected=3` |
| RejectionReason | nvarchar(1000)? | `Rejected` olduqda məcburidir |
| ApprovedUtc | datetime2? | "Yeni əlavə olunanlar" buna görə sıralanır |
| IsHidden, HiddenReason | bit, nvarchar(500)? | Şikayətə görə gizlətmə, statusdan ayrıdır |

**BookStats:** `BookId` (açar), `RatingCount`, `RatingSum`, `DownloadCount`; `RatingAverage` və `RatingScore` bazada hesablanır. Sayğaclar ayrıca cədvəldədir ki, oxucunun endirməsi və ya rəyi menecerin açıq redaktə formasını köhnəltməsin.

**BookAuthor:** `BookId` + `AuthorId` (birgə açar), `SortOrder`. Hər kitabın ən azı bir müəllifi olur.

**BookModerationLog:** `BookId`, `ActorId`, `Action` (Submitted, Approved, Rejected, Resubmitted, Hidden, Unhidden), `Reason?`, `CreatedUtc`.

**Review:** `BookId`, `UserId`, `Rating` (1–5, bazada CHECK), `Text?` (2000), `IsHidden`. Reytinq və rəy bir yazıdır, mətn məcburi deyil. Bir istifadəçinin bir kitaba bir rəyi olur.

**Favorite:** `UserId` + `BookId` (birgə açar), `CreatedUtc`.

**BookDownload:** `UserId` + `BookId` (birgə açar), `FirstDownloadedUtc`, `LastDownloadedUtc`. Eyni adamın təkrar endirməsi sayğacı artırmır.

**Report:** `BookId`, `ReporterId`, `Type` (Copyright, WrongInfo, BrokenFile), `Description`, `Status` (Open, Resolved, Dismissed), `ClosedById?`, `ClosedUtc?`, `Note?`.

### 2.2 Əlavə funksiyaların cədvəlləri (Mərhələ 6)

| Cədvəl | Əsas sahələr | Funksiya |
| :--- | :--- | :--- |
| UserBook | `UserId`+`BookId`, `Shelf?` (WantToRead, Reading, Finished), `ShelvedUtc?` (hazırkı siyahıya düşdüyü vaxt, bitmiş kitabda bitmə günü), `LastPage?`, `LastReadUtc?` | Oxuma davamı, siyahılar, statistika |
| Bookmark | `UserId`+`BookId`+`Page`, `CreatedUtc` | Əlfəcin |
| BookNote | `UserId`, `BookId`, `Page`, `Text` | Səhifə qeydi; bir kitaba ən çox 500, silinəndə bazadan həmişəlik çıxır |
| ReadingGoal | `UserId`+`Year`, `TargetBooks` | İllik hədəf |
| UserInterest | `UserId`+`CategoryId` | Oxucunun seçdiyi maraqlar |
| Collection, CollectionBook | `OwnerId`, `Title`, `SearchTitle`, `Description?`, `Slug`, `IsPublic`; `CollectionId`+`BookId`, `SortOrder` | Kolleksiyalar. Bir oxucuda ən çoxu 100 kolleksiya, birində ən çoxu 100 kitab |
| AuthorFollow | `UserId`+`AuthorId`, `CreatedUtc` | Müəllifi izləmə |
| Notification | `UserId`, `Type` (BookApproved, BookRejected, NewBook, RequestFulfilled, RequestDeclined), `Title`, `BookSlug?`, `BookId?`, `AuthorName?`, `Reason?`, `ReadUtc?`, `CreatedUtc` | Bildirişlər; mətn frontend-də tərcümə olunur |
| BookRequest | `RequesterId`, `Title`, `AuthorName?`, `SearchKey`, `Note?`, `Status` (Open, Fulfilled, Declined), `BookId?`, `Reason?`, `AnsweredById?`, `AnsweredUtc?` | Kitab sorğusu; bir oxucuda eyni anda ən çoxu 20 açıq sorğu |

Oxşar kitablar üçün cədvəl lazım deyil: eyni müəllif, kateqoriya və dilə görə sorğu ilə hesablanır.

### 2.3 İndekslər və silmə qaydaları

- `Book`: (`Status`, `IsHidden`, `ApprovedUtc`), `CategoryId`, `LanguageCode`, `PublishedYear`, `UploadedById`.
- `BookStats`: `DownloadCount`, `RatingScore`.
- `Book.PdfSha256`: silinməmiş və rədd edilməmiş kitablar arasında unikal.
- `Review`: silinməmiş yazılar arasında (`BookId`, `UserId`) unikal.
- `Report`: eyni istifadəçinin eyni kitaba eyni növdə yalnız bir açıq şikayəti ola bilər.
- Kitabı olan kateqoriya və müəllif silinə bilməz.
- `Book`, `Author`, `Category`, `Review` bazadan fiziki silinmir, `IsDeleted` olur. Kolleksiya isə həmişəlik silinir, kitablarına toxunulmur. Geri götürülən açıq sorğu da həmişəlik silinir.

---

## 3. Biznes qaydaları

**Kitabın yolu**

```
Yükləndi → Gözləyir → Təsdiqləndi → (şikayət olsa) Gizlədildi ⇄ Görünür
               ↓  ↑
           Rədd edildi (səbəblə) → düzəldib yenidən göndərmə
```

- Kitab yalnız `Approved` olduqda və gizlədilmədikdə hamıya görünür. Qalan hallarda onu yükləyən, Menecer və Admin görür, başqasına 404 qaytarılır.
- Yükləyən gözləyən və ya rədd edilmiş kitabını düzəldə və silə bilər. Təsdiqlənmiş kitabı yalnız Menecer və Admin dəyişir.
- Müəllif siyahıda yoxdursa, yükləyən yeni ad təklif edir. Kitab təsdiqlənəndə müəllif də görünür.

**Fayl təhlükəsizliyi**

- PDF: uzantı, MIME tipi, `%PDF-` imzası və 50 MB limiti serverdə yoxlanır; fayl açılıb səhifə sayı oxunur. Xarab və parollu PDF qəbul edilmir.
- Şəkil: JPG, PNG və ya WebP, maksimum 5 MB.
- Fayllar `wwwroot`-dan kənarda, təsadüfi adla saxlanır və yalnız icazəni yoxlayan endpoint-dən verilir.
- Üz qabığı seçilməsə, brauzer PDF-in birinci səhifəsindən qabıq yaradır.

**Axtarış:** `SearchTitle` və `SearchName` kiçik hərflə və sadələşdirilmiş yazılır (ə→e, ı→i, ö→o, ş→s...). "eli ve nino" yazan "Əli və Nino"nu tapır.

**Reytinqə görə sıralama:** `RatingScore = (5 × 3.5 + balların cəmi) / (5 + rəy sayı)`. Tək bir 5 ulduzu olan kitab 50 rəyli 4.8-i ötmür. Ekranda adi orta bal göstərilir.

**Rəylər:** rəy, qiymət və kitabın orta balı bir tranzaksiyada yazılır. Menecerin gizlətdiyi rəy bala daxil deyil və müəllifi onu dəyişə və silə bilməz.

**Statistika:** son 12 ay Bakı vaxtı ilə qruplaşdırılır. Endirmə sayında hər oxucu bir kitab üçün bir dəfə sayılır, onlayn oxu sayılmır.

**Oxuma:** kitab açılanda "Oxuyuram" siyahısına keçir, bitmiş kitabı yenidən açmaq onu siyahıdan çıxarmır. İl və aylar Bakı vaxtı ilə sayılır. Sonradan gizlədilən kitab oxucunun illik sayından düşmür.

**Təkrar PDF:** saytda olan, gizlədilmiş və ya yoxlama gözləyən faylın eynisi qəbul edilmir (SHA-256). Rədd edilmiş kitabın faylını başqası göndərə bilər. Eyni kitabın başqa nəşri və ya yenidən saxlanmış faylı fərqli fayl sayılır.

**Oxşar kitablar:** eyni müəllif 4, eyni kateqoriya 2 bal, dil uyğunluğu əlavə 1 bal. Yalnız dili eyni olan kitab oxşar sayılmır. Ən çoxu 6 kitab göstərilir.

**Tövsiyələr:** seçilmiş maraq 3, bəyənilmiş müəllif 3, bəyənilmiş kateqoriya 2 bal; bərabər olduqda reytinq və endirmə sayı. Sevimli, siyahıda olan və ya 4–5 bal verilmiş kitab bəyənilmiş sayılır. Oxucunun yüklədiyi, açdığı, endirdiyi və ya qiymətləndirdiyi kitab tövsiyə olunmur.

**Kolleksiyalar:** yeni kolleksiya bağlıdır, onu yalnız sahibi görür, başqasına 404 qaytarılır. Ümumi siyahıda yalnız açıq və içində kitab olanlar görünür. Sonradan gizlədilən kitab kolleksiyada da görünmür.

**Müəllifi izləmə:** izlənilən müəllifin kitabı təsdiqlənəndə izləyicilərə bir dəfə bildiriş gedir. Kitabı yükləyən özü də izləyirsə, yalnız öz təsdiq bildirişini alır.

**Bildirişlər:** kitab və ya sorğu haqqında qərarla bir tranzaksiyada yazılır, bloklanmış hesaba göndərilmir. Oxunmamışların sayı dəqiqədə bir yenilənir.

**Email:** yalnız oxucunun öz kitabına və ya sorğusuna gələn cavab üçün, onun seçdiyi dildə göndərilir. Yeni kitab xəbəri emailə getmir. SMTP qurulmayıbsa, məktub `src/Liber.Api/App_Data/emails` qovluğuna fayl kimi yazılır.

**Kitab sorğuları:** eyni kitabı (ad və müəllif sadələşdirilmiş yazılışda müqayisə olunur) açıq sorğu varkən ikinci dəfə istəmək olmur. Açıq sorğular daxil olmuş hamıya görünür, kimin istədiyini yalnız Menecer və Admin görür. Sorğuya yalnız saytda görünən kitabla və ya səbəb yazıb rədd etməklə, bir dəfə cavab verilir.

**Populyar kitablar:** endirmə sayına, bərabər olduqda reytinqə görə.

**Hesab:** bloklama, rol və şifrə dəyişikliyi bütün refresh token-ləri ləğv edir; köhnə access token də ən geci 1 dəqiqəyə keçərsiz olur. Son Admin nə bloklana, nə də rolunu itirə bilər.

---

## 4. İcazələr

| Əməliyyat | Qonaq | İstifadəçi | Menecer | Admin |
| :--- | :---: | :---: | :---: | :---: |
| Kitab, müəllif, rəylərə baxış, axtarış | ✅ | ✅ | ✅ | ✅ |
| Açıq kolleksiyalara baxış | ✅ | ✅ | ✅ | ✅ |
| Onlayn oxuma, endirmə | – | ✅ | ✅ | ✅ |
| Sevimlilər, rəy, şikayət, kitab yükləmə, maraqlar, öz kolleksiyaları, müəllifi izləmə, bildirişlər, kitab sorğusu | – | ✅ | ✅ | ✅ |
| Kitabı təsdiq, rədd və gizlətmə | – | – | ✅ | ✅ |
| Kitab, müəllif və kateqoriya idarəsi | – | – | ✅ | ✅ |
| Rəy gizlətmə, şikayətlərin həlli, kitab sorğularına cavab | – | – | ✅ | ✅ |
| İstifadəçilər, bloklama, rol təyini | – | – | – | ✅ |
| Ümumi statistika | – | – | – | ✅ |

İcazəni backend siyasətləri (`[Authorize(Policy = ...)]`) və sahiblik yoxlaması təmin edir. Frontend yalnız uyğun menyu və səhifələri göstərir.

---

## 5. Səhifələr

| Interfeys | Ünvanlar |
| :--- | :--- |
| Ümumi | `/`, `/books`, `/books/:slug`, `/authors`, `/authors/:slug`, `/categories`, `/categories/:slug`, `/collections`, `/collections/:slug`, `/login`, `/register`, `/forgot-password`, `/reset-password`, 403, 404 |
| İstifadəçi | `/books/:slug/read`, `/reading`, `/reading/statistics`, `/favorites`, `/upload`, `/my-uploads`, `/my-uploads/:id`, `/requests`, `/notifications`, `/profile` |
| Menecer | `/manager`, `/manager/pending`, `/manager/pending/:id`, `/manager/books`, `/manager/authors`, `/manager/categories`, `/manager/reviews`, `/manager/reports`, `/manager/requests` |
| Admin | `/admin` (statistika), menecerin bütün bölmələri `/admin/...` altında, `/admin/users` |

Hər interfeysin öz layout-u və sidebar-ı var. Menecer və Admin eyni işi görən səhifələrdə ortaq komponentlərdən istifadə edir, kod təkrarlanmır.

**Sidebar:** bağlı halda yalnız ikonlar qalır, vəziyyəti yadda saxlanır, mobildə gizlənir və düymə ilə açılır. İstifadəçi menyusu: Ana səhifə, Kitablar, Kateqoriyalar (alt menyu), Müəlliflər, Kolleksiyalar, Oxu siyahıları, Oxu statistikası, Sevimlilər, Kitab yüklə, Yüklədiklərim, Kitab sorğuları, Profil. Bildirişlər hər üç interfeysdə yuxarıdakı zəng düyməsindən açılır. Menecerin əsas səhifəsində (`/manager`) gözləyən kitabların, açıq şikayətlərin və açıq sorğuların sayı görünür.

**Dizayn**

- **Rəf:** kitablar taxta rəf xəttinin üstündə dayanır, üzərinə gələndə qabıq yüngülcə önə çıxır.
- **Rənglər:** light rejimdə çəhrayı-ağ fon, lila, çəhrayı və şaftalı; dark rejimdə tünd göy fon, pastel göy, yaşıl və firuzəyi. Pastel fonun üstündə mətn həmişə tünddür, hər kateqoriyanın öz rəngi var. Bütün rənglər `client/src/styles/tokens.css` faylındadır.
- **Şriftlər:** başlıqda serif, mətndə sans-serif. Seçimdən əvvəl Ə ə İ ı Ğ ğ Ş ş hərfləri yoxlanır, şriftlər saytın özündən yüklənir.
- **Rol fərqi:** istifadəçi hissəsi oxu zalı, menecer hissəsi redaktor masası, admin hissəsi arxiv kataloqu ovqatındadır.
- **Animasiya:** yalnız `transform` və `opacity`; sistemdə "animasiyanı azalt" seçilibsə, söndürülür.

---

## 6. Mərhələlər

| № | Nə hazır olacaq | Necə yoxlanacaq |
| :---: | :--- | :--- |
| **1** | Bu sənəd | Oxuyub təsdiqləyirsən |
| **2. Hesab və rollar** | Solution, baza, Identity + JWT, şifrə yeniləmə, profil, istifadəçi və rol idarəsi; React skeleti, 3 layout, sidebar, light/dark, AZ/EN | Qeydiyyat, giriş, rol dəyişmə; Scalar-da rolsuz sorğuya 403 |
| **3. Kitab, kateqoriya, müəllif** | Siyahı, detal, axtarış, filtr, sıralama, səhifələmə, ana səhifə, idarəetmə formaları, nümunə məlumat | Filtrləri birləşdirmək, "eli" ilə "Əli" tapmaq |
| **4. Yükləmə və təsdiq** | PDF yükləmə və yoxlanması, "Yüklədiklərim", təsdiq/rədd, PDF-ə baxış | Adı `.pdf` edilmiş şəkil və 50 MB-dan böyük fayl rədd olunur; başqa istifadəçi gözləyən kitabı görmür |
| **5. Oxuyucu, sevimlilər, rəylər** | pdf.js oxuyucu, endirmə, sevimlilər, reytinq və rəy, şikayət, gizlətmə, statistika | Oxumaq, endirmək, rəy yazmaq, şikayəti həll etmək |
| **6A. Oxuma** | Oxuma davamı, əlfəcin, qeyd, böyütmə, tam ekran, siyahılar, hədəf, şəxsi statistika | Oxuyucunu bağlayıb eyni səhifədən davam etmək |
| **6B. Kəşf** | Oxşar kitablar, tövsiyələr, kolleksiyalar, təkrar PDF-in bloklanması | Eyni PDF-i iki dəfə yükləmək |
| **6C. Əlaqə** | Müəllifi izləmə, sayt daxili və email bildirişləri, kitab sorğusu | Kitabı təsdiqləyib bildirişi görmək |

Light/dark, iki dil və hash-in hesablanması əvvəldən qurulur, çünki sonradan əlavə etmək bütün səhifələri və faylları yenidən işləmək deməkdir.

Hər mərhələnin sonunda build xətasız və testlər yaşıl olur, hesabat yazılır və təsdiqin gözlənilir. Yoxlanmış hissələr mənalı lokal commit-lərə bölünür, GitHub-a yalnız sən istəyəndə göndərilir.

---

## 7. Təsdiqlənmiş qərarlar

Tələblərdə açıq qalan və ya bir-birindən fərqlənən məqamlar üzrə qərarlar.

| № | Məqam | Qərar |
| :---: | :--- | :--- |
| 1 | Qonaq PDF oxuya bilərmi? | Xeyr. Oxuma və endirmə üçün giriş lazımdır |
| 2 | Mətnin bir yerində 3 rol, digərində Menecer də var | Menecer əlavə olunur, icazələr 4-cü bölmədəki kimidir |
| 3 | Təsdiqlənməmiş faylı kim görür? | Yükləyən, Admin və Menecer (təsdiqi o verir) |
| 4 | JavaScript, yoxsa TypeScript? | TypeScript |
| 5 | Qeydiyyatda email təsdiqi | Məcburi deyil |
| 6 | Email göndərmə | Lokal işdə emaillər qovluğa fayl kimi yazılır; SMTP məlumatı veriləndə real göndərilir |
