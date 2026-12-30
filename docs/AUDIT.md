# Liber: təhlükəsizlik və keyfiyyət auditi

Tarix: 30 dekabr 2026. Yoxlanan versiya: `3245eee`.

Backend kodu, saytın sessiya və fayl hissəsi, git tarixçəsi və asılılıqlar yoxlanıb. Şübhəli yerlər müvəqqəti baza ilə və ya saytdan kənar kiçik proqramda real sınanıb. «Koddan» yazılan tapıntı yalnız kodu oxumaqla müəyyən edilib.

## Kritik

| № | Tapıntı | Necə yoxlanıb | Vəziyyət |
| :--- | :--- | :--- | :--- |
| K1 | Adi hesabı olan hər kəs bir PDF ilə bütün saytı dayandıra bilirdi. 2 MB-lıq fayl (iç-içə 20 000 səhifə qovluğu) prosesi `Stack overflow` ilə bitirir, 79 KB-lıq fayl (dövrə vuran qovluqlar) yaddaşı doldurur. Bunları `try/catch` tutmur. | Sınanıb | Düzəldilib: `625535b`. PDF ayrı prosesdə, 512 MB yaddaş və 20 saniyə limiti ilə yoxlanır |

## Yüksək

| № | Tapıntı | Necə yoxlanıb | Vəziyyət |
| :--- | :--- | :--- | :--- |
| Y1 | Bir hesab istədiyi qədər 50 MB-lıq kitab göndərib diski doldura bilirdi. | Koddan | Düzəldilib: `949da68`. Gözləyən və rədd edilmiş kitablar birlikdə ən çoxu 20 |
| Y2 | 259 KB-lıq şəkil (8000 × 8000) emal vaxtı 244 MB yaddaş tutur, eyni anda göndərilən şəkillərin sayı isə məhdud deyildi. | Sınanıb | Düzəldilib: `625535b`. Eyni anda ən çoxu 2 şəkil emal olunur |

## Orta

| № | Tapıntı | Necə yoxlanıb | Vəziyyət |
| :--- | :--- | :--- | :--- |
| O1 | Gizlədilmiş və silinmiş kitabın rəylərini ID-ni bilən qonaq oxuyurdu. | Sınanıb | Düzəldilib: `3a9ad92`. Cavab 404-dür |
| O2 | Gizlədilmiş və silinmiş kitabın üz qabığı köhnə linklə açılırdı. | Koddan | Düzəldilib: `3a9ad92`. Kitab gizlədiləndə və silinəndə qabığın ünvanı dəyişir |
| O3 | Şifrə yeniləmə limiti yalnız IP üzrə idi, bir ünvana ardıcıl 9 məktub getdi. | Sınanıb | Düzəldilib: `7b5b9c2`. Bir hesaba saatda ən çoxu 3 məktub |
| O4 | Hazırkı şifrəni səhv yazmaq məhdud deyildi, 40 cəhd bloklanmadı. | Sınanıb | Düzəldilib: `7b5b9c2`. 15 dəqiqədə 5 cəhd |
| O5 | Rəy, şikayət və kitab sorğusu üçün dəqiqəlik limit yox idi. | Sınanıb | Düzəldilib: `7b5b9c2`. Dəqiqədə 10 rəy, 5 şikayət, 5 sorğu |
| O6 | Göndərilməyən email təkrar cəhd olmadan itirdi, vaxt aşımı isə email işini tam dayandıra bilərdi. | Koddan | Düzəldilib: `309ce70`. 3 təkrar cəhd var. API dayansa, növbə yenə itir |
| O7 | Production-da SMTP yazılmasa, məktublar xəbərdarlıqsız fayla yazılırdı. | Koddan | Düzəldilib: `309ce70`. İşə düşəndə loga xəbərdarlıq yazılır |
| O8 | Email ünvanının istifadəçiyə məxsus olduğu yoxlanmır, başqasının ünvanı ilə qeydiyyat mümkündür. | Koddan | Açıq, qərar lazımdır |
| O9 | Menecer kitabı siləndə PDF diskdə qalır. Onu heç kim aça bilmir, amma müəllif hüququ şikayətində faylın özü də silinməlidir. | Koddan | Açıq, qərar lazımdır |
| O10 | Saytın cavablarında `Content-Security-Policy`, `X-Frame-Options` və `Referrer-Policy` yoxdur. | Koddan | Açıq, yerləşdirmə ilə |
| O11 | Proxy arxasında bütün istifadəçilər bir IP kimi görünə bilər, onda IP limiti hamıya birdən tətbiq olunar. | Koddan | Açıq, yerləşdirmə ilə |
| O12 | Baza yalnız `Development` mühitində özü yenilənir, bazanın və PDF-lərin ehtiyat nüsxəsi qurulmayıb. | Koddan | Açıq, yerləşdirmə ilə |

## Aşağı

| № | Tapıntı | Vəziyyət |
| :--- | :--- | :--- |
| A1 | Qeydiyyat və bloklanmış giriş cavabından email-in saytda olub-olmadığı bilinir. | Saxlanılıb, formanın aydın xəta göstərməsi üçün |
| A2 | Rəy və ya sorğu eyni anda iki dəfə göndərilsə, say limiti bir vahid aşıla bilər. | Saxlanılıb |

## Problem tapılmayan yerlər

- **PDF faylları:** gözləyən, rədd edilmiş və gizli kitabı yalnız yükləyən, menecer və admin açır, başqasına 404, qonağa 401 qaytarılır.
- **Şəxsi məlumat:** qeyd, əlfəcin, oxu siyahısı, hədəf, kolleksiya, bildiriş, yükləmə və sorğular yalnız sahibinin ID-si ilə axtarılır.
- **Sessiya:** bloklama, rol və şifrə dəyişikliyi açıq sessiyaları dərhal bağlayır. Yeniləmə tokeni bir dəfə işləyir, bazada yalnız hash saxlanır.
- **CSRF və XSS:** cookie `HttpOnly` və `SameSite=Strict`-dir, saytda xam HTML göstərilmir, email mətnləri kodlaşdırılır.
- **SQL:** bütün sorğular parametrlidir.
- **Sirlər:** git tarixçəsində real açar və şifrə tapılmadı.
- **Asılılıqlar:** NuGet və npm paketlərində məlum boşluq yoxdur (30 dekabr 2026).
