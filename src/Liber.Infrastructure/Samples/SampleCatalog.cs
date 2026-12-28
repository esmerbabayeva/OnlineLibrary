using Liber.Domain.Common;

namespace Liber.Infrastructure.Samples;

internal sealed record SampleCategory(string Key, string NameAz, string NameEn, string Icon);

internal sealed record SampleAuthor(
    string Key, string Name, string? Country, PartialDate Birth, PartialDate Death, string BioAz, string BioEn);

internal sealed record SampleBook(
    string Title, string AuthorKeys, string CategoryKey, string Language, int? Year, int Downloads, string Description);

/// <summary>Real works in the public domain. Only the attached PDF files are placeholders.</summary>
internal static class SampleCatalog
{
    private static readonly PartialDate Unknown = new(null, null, null);

    private static PartialDate On(int year, int? month = null, int? day = null) => new(year, month, day);

    public static readonly SampleCategory[] Categories =
    [
        new("poetry", "Poeziya", "Poetry", "feather"),
        new("novel", "Roman", "Novels", "book-open"),
        new("drama", "Dram", "Drama", "drama"),
        new("story", "Hekayə və povest", "Short stories", "scroll-text"),
        new("epic", "Dastan və folklor", "Epics and folklore", "swords"),
        new("children", "Uşaq ədəbiyyatı", "Children's books", "rabbit"),
        new("history", "Tarix", "History", "landmark"),
        new("philosophy", "Fəlsəfə", "Philosophy", "lightbulb"),
        new("science", "Elm", "Science", "microscope")
    ];

    public static readonly SampleAuthor[] Authors =
    [
        new("nizami", "Nizami Gəncəvi", "AZ", On(1141), On(1209),
            "Gəncədə yaşayıb-yaratmış şair, \"Xəmsə\"nin müəllifi. Beş poeması Şərq ədəbiyyatına yüzillər boyu təsir edib.",
            "A poet who lived in Ganja and wrote the Khamsa. Its five long poems shaped Eastern literature for centuries."),
        new("fuzuli", "Məhəmməd Füzuli", null, On(1494), On(1556),
            "Azərbaycan, fars və ərəb dillərində yazmış şair. Qəzəlləri və \"Leyli və Məcnun\" poeması ilə tanınır.",
            "A poet who wrote in Azerbaijani, Persian and Arabic, known for his ghazals and the poem Leyli and Majnun."),
        new("axundzade", "Mirzə Fətəli Axundzadə", "AZ", On(1812, 7, 12), On(1878, 3, 9),
            "Azərbaycan dramaturgiyasının banisi, maarifçi və filosof. Altı komediya yazıb.",
            "The founder of Azerbaijani drama, an enlightener and philosopher who wrote six comedies."),
        new("bakixanov", "Abbasqulu ağa Bakıxanov", "AZ", On(1794), On(1847),
            "Tarixçi, şair və maarifçi. Azərbaycan tarixşünaslığının əsasını qoyanlardan biridir.",
            "A historian, poet and enlightener, one of the founders of Azerbaijani historiography."),
        new("memmedquluzade", "Cəlil Məmmədquluzadə", "AZ", On(1869), On(1932, 1, 4),
            "Yazıçı, dramaturq və \"Molla Nəsrəddin\" jurnalının redaktoru. Satirik hekayə və pyesləri ilə tanınır.",
            "A writer, playwright and the editor of the magazine Molla Nasraddin, known for satirical stories and plays."),
        new("sabir", "Mirzə Ələkbər Sabir", "AZ", On(1862, 5, 30), On(1911, 7, 12),
            "Satirik şair. Şeirlərinin çoxu \"Molla Nəsrəddin\" jurnalında çap olunub.",
            "A satirical poet whose work appeared mostly in the magazine Molla Nasraddin."),
        new("hacibeyli", "Üzeyir Hacıbəyli", "AZ", On(1885, 9, 18), On(1948, 11, 23),
            "Bəstəkar və dramaturq, Şərqdə ilk operanın müəllifi. Musiqili komediyalarının mətnini özü yazıb.",
            "A composer and playwright, the author of the first opera in the East. He wrote the texts of his musical comedies himself."),
        new("cavid", "Hüseyn Cavid", "AZ", On(1882, 10, 24), On(1941, 12, 5),
            "Romantik şair və dramaturq. Mənzum faciələri Azərbaycan teatrının əsas əsərlərindəndir.",
            "A romantic poet and playwright whose verse tragedies are central to Azerbaijani theatre."),
        new("cabbarli", "Cəfər Cabbarlı", "AZ", On(1899, 3, 20), On(1934, 12, 31),
            "Dramaturq, şair və ssenarist. Pyesləri XX əsrin əvvəlində dəyişən cəmiyyətdən bəhs edir.",
            "A playwright, poet and screenwriter whose plays follow a society changing in the early 20th century."),
        new("folklore", "Xalq ədəbiyyatı", null, Unknown, Unknown,
            "Müəllifi bilinməyən, nəsildən-nəslə ötürülən dastan və nağıllar.",
            "Epics and tales without a known author, handed down through generations."),
        new("shakespeare", "William Shakespeare", "GB", On(1564, 4), On(1616, 4, 23),
            "İngilis dramaturqu və şairi. Pyesləri dünyada ən çox səhnələşdirilən əsərlərdəndir.",
            "An English playwright and poet whose plays are among the most performed in the world."),
        new("austen", "Jane Austen", "GB", On(1775, 12, 16), On(1817, 7, 18),
            "İngilis yazıçısı. Altı romanında dövrünün ailə və cəmiyyət həyatını incə yumorla təsvir edib.",
            "An English novelist whose six major novels describe family and society with quiet irony."),
        new("carroll", "Lewis Carroll", "GB", On(1832, 1, 27), On(1898, 1, 14),
            "İngilis yazıçısı və riyaziyyatçısı, Alisa haqqında kitabların müəllifi.",
            "An English writer and mathematician, the author of the Alice books."),
        new("darwin", "Charles Darwin", "GB", On(1809, 2, 12), On(1882, 4, 19),
            "İngilis təbiətşünası, təbii seçmə nəzəriyyəsinin müəllifi.",
            "An English naturalist who developed the theory of natural selection."),
        new("tolstoy", "Lev Tolstoy", "RU", On(1828, 9, 9), On(1910, 11, 20),
            "Rus yazıçısı, \"Hərb və sülh\" və \"Anna Karenina\" romanlarının müəllifi.",
            "A Russian writer, the author of War and Peace and Anna Karenina."),
        new("dostoyevski", "Fyodor Dostoyevski", "RU", On(1821, 11, 11), On(1881, 2, 9),
            "Rus yazıçısı. Romanlarında günah, vicdan və azadlıq mövzularını araşdırıb.",
            "A Russian writer whose novels explore guilt, conscience and freedom."),
        new("kemal", "Namık Kemal", "TR", On(1840, 12, 21), On(1888, 12, 2),
            "Türk yazıçısı, şairi və jurnalisti, Tənzimat dövrü ədəbiyyatının əsas simalarından biri.",
            "A Turkish writer, poet and journalist, a leading figure of Tanzimat literature."),
        new("jgrimm", "Jacob Grimm", "DE", On(1785, 1, 4), On(1863, 9, 20),
            "Alman dilçisi. Qardaşı Wilhelm ilə birlikdə alman xalq nağıllarını toplayıb.",
            "A German linguist who collected German folk tales together with his brother Wilhelm."),
        new("wgrimm", "Wilhelm Grimm", "DE", On(1786, 2, 24), On(1859, 12, 16),
            "Alman filoloqu, Qrimm qardaşlarının kiçiyi.",
            "A German philologist, the younger of the Brothers Grimm."),
        new("aurelius", "Marcus Aurelius", "IT", On(121, 4, 26), On(180, 3, 17),
            "Roma imperatoru və stoik filosof.",
            "A Roman emperor and Stoic philosopher."),
        new("aristotle", "Aristotel", "GR", On(-384), On(-322),
            "Qədim yunan filosofu, Platonun tələbəsi. Məntiq, etika və təbiət haqqında əsərlər yazıb.",
            "An ancient Greek philosopher and student of Plato who wrote on logic, ethics and nature.")
    ];

    public static readonly SampleBook[] Books =
    [
        new("Leyli və Məcnun", "nizami", "poetry", "az", 1188, 412,
            "Qovuşa bilməyən iki gəncin sevgisi haqqında poema. \"Xəmsə\"nin üçüncü əsəridir və sonrakı yüzilliklərdə onlarla şairə ilham verib."),
        new("Xosrov və Şirin", "nizami", "poetry", "az", 1180, 287,
            "Sasani şahı Xosrovla Şirinin sevgi macərası. Poemada Fərhadın dağ yardığı məşhur səhnə də var."),
        new("Yeddi gözəl", "nizami", "poetry", "az", 1197, 198,
            "Bəhram Gurun həyatı və yeddi gözəlin ona danışdığı yeddi nağıl. Hər nağıl bir rəng və həftənin bir günü ilə bağlıdır."),
        new("Leyli və Məcnun", "fuzuli", "poetry", "az", 1536, 356,
            "Məşhur sevgi hekayəsinin Azərbaycan dilində yazılmış ən tanınmış variantı."),
        new("Hophopnamə", "sabir", "poetry", "az", 1912, 243,
            "Sabirin satirik şeirlər toplusu. Şairin ölümündən sonra çap olunub və cəhaləti kəskin tənqid edir."),
        new("Müsyö Jordan və Dərviş Məstəli şah", "axundzade", "drama", "az", 1851, 121,
            "Qarabağa gələn fransız alimi və özünü sehrbaz kimi təqdim edən dərviş haqqında komediya."),
        new("Hacı Qara", "axundzade", "drama", "az", 1852, 134,
            "Xəsis tacir Hacı Qaranın qaçaqmalçılıq sərgüzəşti. Axundzadənin ən çox səhnələşdirilən komediyalarındandır."),
        new("Aldanmış kəvakib", "axundzade", "story", "az", 1857, 96,
            "Ulduzların təsirindən qorxub taxtını müvəqqəti sərrac Yusifə verən Şah Abbas haqqında povest."),
        new("Ölülər", "memmedquluzade", "drama", "az", 1909, 318,
            "Ölüləri dirildəcəyini deyən fırıldaqçı Şeyx Nəsrullah və ona inanan şəhər haqqında tragikomediya."),
        new("Danabaş kəndinin əhvalatları", "memmedquluzade", "story", "az", 1894, 205,
            "Kənd həyatından bəhs edən povest. Kiçik bir eşşək əhvalatının arxasında zorakılıq və haqsızlıq dayanır."),
        new("Poçt qutusu", "memmedquluzade", "story", "az", 1904, 377,
            "Poçt qutusunu ilk dəfə görən kəndli Novruzəlinin başına gələnlər haqqında qısa hekayə."),
        new("O olmasın, bu olsun", "hacibeyli", "drama", "az", 1910, 264,
            "\"Məşədi İbad\" adı ilə də tanınan musiqili komediya: yaşlı tacir gənc qızla evlənmək istəyir."),
        new("Arşın mal alan", "hacibeyli", "drama", "az", 1913, 301,
            "Evlənəcəyi qızı əvvəlcədən görmək üçün parçasatan qiyafəsinə girən Əsgər haqqında musiqili komediya."),
        new("Şeyx Sənan", "cavid", "drama", "az", 1914, 167,
            "Etiqadla sevgi arasında qalan şeyx haqqında mənzum faciə."),
        new("İblis", "cavid", "drama", "az", 1918, 189,
            "Müharibə və insanın içindəki şər haqqında mənzum faciə. İblis obrazı insanın öz əməllərini ona göstərir."),
        new("Sevil", "cabbarli", "drama", "az", 1928, 176,
            "Ailəsində alçaldılan Sevilin öz yolunu tapması haqqında pyes. Sonradan opera və film kimi də işlənib."),
        new("Kitabi-Dədə Qorqud", "folklore", "epic", "az", null, 395,
            "Oğuz türklərinin həyatından bəhs edən dastan. Müqəddimədən və boylardan ibarətdir."),
        new("Koroğlu", "folklore", "epic", "az", null, 228,
            "Atasının qisasını almaq üçün Çənlibeldə dəstə toplayan Koroğlu haqqında qəhrəmanlıq dastanı."),
        new("Gülüstani-İrəm", "bakixanov", "history", "az", 1841, 88,
            "Şirvan və Dağıstanın qədim dövrdən 1813-cü ilə qədərki tarixi."),
        new("Hamlet", "shakespeare", "drama", "en", 1603, 333,
            "The Prince of Denmark learns how his father died and must decide what to do about it."),
        new("Pride and Prejudice", "austen", "novel", "en", 1813, 421,
            "Elizabeth Bennet and Mr Darcy misjudge each other at first sight and slowly learn to look again."),
        new("Emma", "austen", "novel", "en", 1815, 152,
            "A clever young woman is sure she can arrange other people's marriages. She is usually wrong."),
        new("Alice's Adventures in Wonderland", "carroll", "children", "en", 1865, 366,
            "Alice follows a white rabbit down a hole into a world where nothing keeps to its usual size or sense."),
        new("On the Origin of Species", "darwin", "science", "en", 1859, 174,
            "Darwin's argument that species change over time through natural selection."),
        new("Meditations", "aurelius", "philosophy", "en", null, 259,
            "Private notes of a Roman emperor on duty, change and keeping a calm mind."),
        new("Nicomachean Ethics", "aristotle", "philosophy", "en", null, 143,
            "Aristotle asks what a good life is and how character is formed by habit."),
        new("Анна Каренина", "tolstoy", "novel", "ru", 1878, 211,
            "Роман о любви Анны и Вронского и о поисках смысла, которыми живёт Левин."),
        new("Преступление и наказание", "dostoyevski", "novel", "ru", 1866, 298,
            "Бывший студент Раскольников совершает убийство и остаётся наедине со своей совестью."),
        new("İntibah", "kemal", "novel", "tr", 1876, 77,
            "Tecrübesiz bir gencin yanlış bir aşk yüzünden sürüklendiği yıkımı anlatan roman."),
        new("Kinder- und Hausmärchen", "jgrimm,wgrimm", "children", "de", 1812, 185,
            "Die Märchensammlung der Brüder Grimm mit Hänsel und Gretel, Rapunzel und vielen anderen.")
    ];
}
