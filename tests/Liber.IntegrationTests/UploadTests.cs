using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Liber.Application.Common;
using Liber.Domain.Catalog;
using Liber.Infrastructure.Persistence;
using Liber.Tests;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Liber.IntegrationTests;

public class UploadTests(LiberApiFactory api) : IClassFixture<LiberApiFactory>
{
    private const string Uploads = "/api/v1/me/uploads";
    private const string Manage = "/api/v1/manage";

    private static byte[] NewPdf(int pages = 1) => TestPdf.Create(pages, note: Guid.NewGuid().ToString("N"));

    private static string Unique(string text) => $"{text} {Guid.NewGuid().ToString("N")[..8]}";

    private Task<TestUser> StaffAsync() => api.LoginAsync(LiberApiFactory.AdminEmail);

    [Fact]
    public async Task Upload_stays_private_until_it_is_approved()
    {
        var (uploader, other, staff) = (await api.RegisterAsync(), await api.RegisterAsync(), await StaffAsync());
        var form = await NewFormAsync(staff);
        var pdf = TestPdf.Create(pages: 3);
        var id = await UploadAsync(uploader, form with { Pdf = pdf });
        var file = $"/api/v1/books/{id}/pdf";

        await HttpAssert.ProblemAsync(await api.CreateClient().GetAsync(file), 401, "auth.required");
        await HttpAssert.ProblemAsync(await other.Client.GetAsync(file), 404, "book.not_found");
        await HttpAssert.ProblemAsync(await other.Client.GetAsync($"{Uploads}/{id}"), 404, "book.not_found");
        await HttpAssert.ProblemAsync(await other.Client.DeleteAsync($"{Uploads}/{id}"), 404, "book.not_found");
        Assert.Equal(pdf, await uploader.Client.GetByteArrayAsync(file));
        Assert.Equal(pdf, await staff.Client.GetByteArrayAsync(file));
        Assert.Equal(0, await PublicCountAsync(form.Title));

        var review = await ReviewAsync(staff, id);
        Assert.Equal(3, review.GetProperty("pageCount").GetInt32());
        Assert.Equal(HttpStatusCode.NoContent, (await ApproveAsync(staff, id, review)).StatusCode);

        Assert.Equal(1, await PublicCountAsync(form.Title));
        Assert.Equal(pdf, await other.Client.GetByteArrayAsync(file));
        await HttpAssert.ProblemAsync(await api.CreateClient().GetAsync(file), 401, "auth.required");
    }

    [Fact]
    public async Task Rejected_hidden_and_deleted_books_are_closed_to_others()
    {
        var (uploader, other, staff) = (await api.RegisterAsync(), await api.RegisterAsync(), await StaffAsync());
        var form = await NewFormAsync(staff);
        async Task AssertClosedAsync(Guid id)
        {
            await HttpAssert.ProblemAsync(await other.Client.GetAsync($"/api/v1/books/{id}/pdf"), 404, "book.not_found");
            await HttpAssert.ProblemAsync(await other.Client.GetAsync($"/api/v1/books/{id}/download"), 404, "book.not_found");
            await HttpAssert.ProblemAsync(await api.CreateClient().GetAsync($"/api/v1/books/{id}/download"), 401, "auth.required");
            await HttpAssert.ProblemAsync(await api.CreateClient().GetAsync($"/api/v1/books/{id}/reviews"), 404, "book.not_found");
        }
        async Task<string> CoverAsync(Guid id) => $"/api/v1/covers/{(await ReviewAsync(staff, id)).GetProperty("coverKey").GetString()}";

        var rejected = await UploadAsync(uploader, form);
        await RejectAsync(staff, rejected);
        await AssertClosedAsync(rejected);
        await HttpAssert.ProblemAsync(await other.Client.GetAsync($"{Uploads}/{rejected}"), 404, "book.not_found");

        var id = await UploadAsync(uploader, form with { Pdf = NewPdf() });
        await ApproveAsync(staff, id, await ReviewAsync(staff, id));
        await other.Client.PutAsJsonAsync($"/api/v1/me/books/{id}/review", new { rating = 5, text = "Oxudum" });
        var publicCover = await CoverAsync(id);
        Assert.Equal(HttpStatusCode.OK, (await api.CreateClient().GetAsync(publicCover)).StatusCode);

        await staff.Client.PostAsJsonAsync($"{Manage}/books/{id}/hide", new { reason = "Şikayət" });
        await AssertClosedAsync(id);
        await HttpAssert.ProblemAsync(await api.CreateClient().GetAsync(publicCover), 404, "file.not_found");
        var hiddenCover = await CoverAsync(id);
        Assert.Equal(HttpStatusCode.OK, (await staff.Client.GetAsync(hiddenCover)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await uploader.Client.GetAsync($"/api/v1/books/{id}/pdf")).StatusCode);

        await staff.Client.PostAsync($"{Manage}/books/{id}/unhide", null);
        Assert.Equal(1, (await api.CreateClient().GetFromJsonAsync<JsonElement>($"/api/v1/books/{id}/reviews")).GetProperty("totalCount").GetInt32());
        await staff.Client.DeleteAsync($"{Manage}/books/{id}");
        await AssertClosedAsync(id);
        await HttpAssert.ProblemAsync(await api.CreateClient().GetAsync(hiddenCover), 404, "file.not_found");
    }

    [Fact]
    public async Task Refused_files_leave_nothing_behind()
    {
        var (uploader, form) = (await api.RegisterAsync(), await NewFormAsync(await StaffAsync()));
        var before = (api.CountStoredFiles(StorageFolders.Books), api.CountStoredFiles(StorageFolders.Covers));
        byte[] tooLarge = [.. TestPdf.Create(), .. new byte[50 * 1024 * 1024]];

        async Task AssertRefusedAsync(BookForm refused, int status, string code) =>
            await HttpAssert.ProblemAsync(await uploader.Client.PostAsync(Uploads, refused.ToContent()), status, code);

        await AssertRefusedAsync(form with { Pdf = Png }, 400, "file.pdf_invalid");
        await AssertRefusedAsync(form with { Pdf = tooLarge }, 400, "file.pdf_too_large");
        await AssertRefusedAsync(form with { Pdf = [.. tooLarge, .. new byte[10 * 1024 * 1024]] }, 413, "file.too_large");
        await AssertRefusedAsync(form with { Pdf = null }, 400, "file.pdf_required");
        await AssertRefusedAsync(form with { Cover = null }, 400, "book.cover_required");
        await AssertRefusedAsync(form with { Cover = TestPdf.Create() }, 400, "file.image_invalid");
        await AssertRefusedAsync(form with { CategoryId = Guid.NewGuid() }, 400, "book.category_invalid");

        Assert.Equal(before, (api.CountStoredFiles(StorageFolders.Books), api.CountStoredFiles(StorageFolders.Covers)));
        var mine = await uploader.Client.GetFromJsonAsync<JsonElement>(Uploads);
        Assert.Equal(0, mine.GetProperty("totalCount").GetInt32());
    }

    [Fact]
    public async Task Hostile_pdf_is_refused_and_the_site_keeps_working()
    {
        var (uploader, form) = (await api.RegisterAsync(), await NewFormAsync(await StaffAsync()));

        foreach (var hostile in new[] { TestPdf.CreateDeep(levels: 20_000), TestPdf.CreateRing(folders: 1_001) })
            await HttpAssert.ProblemAsync(
                await uploader.Client.PostAsync(Uploads, (form with { Pdf = hostile }).ToContent()), 400, "file.pdf_damaged");

        await UploadAsync(uploader, form);
    }

    [Fact]
    public async Task Reader_has_a_limited_number_of_books_waiting()
    {
        var (uploader, staff) = (await api.RegisterAsync(), await StaffAsync());
        var form = await NewFormAsync(staff);
        Guid last = default;
        for (var i = 0; i < Book.MaxUnpublishedPerReader; i++) last = (await api.AddPendingBookAsync(uploader.Id)).Id;

        await HttpAssert.ProblemAsync(await uploader.Client.PostAsync(Uploads, form.ToContent()), 409, "book.upload_limit_reached");
        await RejectAsync(staff, last);
        await HttpAssert.ProblemAsync(await uploader.Client.PostAsync(Uploads, form.ToContent()), 409, "book.upload_limit_reached");

        Assert.Equal(HttpStatusCode.NoContent, (await uploader.Client.DeleteAsync($"{Uploads}/{last}")).StatusCode);
        await UploadAsync(uploader, form);
    }

    [Fact]
    public async Task Form_errors_name_their_fields()
    {
        var (uploader, form) = (await api.RegisterAsync(), await NewFormAsync(await StaffAsync()));
        var response = await uploader.Client.PostAsync(Uploads, (form with { Title = " ", Authors = [], RightsConfirmed = false }).ToContent());
        var errors = (await HttpAssert.ProblemAsync(response, 400, "validation.failed")).GetProperty("errors");
        Assert.Equal("validation.required", errors.GetProperty("title")[0].GetString());
        Assert.Equal("validation.author_required", errors.GetProperty("authors")[0].GetString());
        Assert.Equal("validation.rights_required", errors.GetProperty("rightsConfirmed")[0].GetString());
    }

    [Fact]
    public async Task Rejected_upload_is_corrected_and_sent_again()
    {
        var (uploader, staff) = (await api.RegisterAsync(), await StaffAsync());
        var form = await NewFormAsync(staff);
        var id = await UploadAsync(uploader, form);
        var opened = await ReviewAsync(staff, id);
        var rowVersion = opened.GetProperty("rowVersion").GetString();

        var withoutReason = await staff.Client.PostAsJsonAsync($"{Manage}/books/{id}/reject", new { reason = " ", rowVersion });
        await HttpAssert.ProblemAsync(withoutReason, 400, "validation.failed");
        var rejected = await staff.Client.PostAsJsonAsync($"{Manage}/books/{id}/reject", new { reason = "Səhifələr çatmır", rowVersion });
        Assert.Equal(HttpStatusCode.NoContent, rejected.StatusCode);

        var shown = await uploader.Client.GetFromJsonAsync<JsonElement>($"{Uploads}/{id}");
        Assert.Equal("Rejected", shown.GetProperty("status").GetString());
        Assert.Equal("Səhifələr çatmır", shown.GetProperty("rejectionReason").GetString());

        var oldPdf = await PdfKeyAsync(id);
        var corrected = form with { Pdf = TestPdf.Create(pages: 9), Cover = null, RowVersion = shown.GetProperty("rowVersion").GetString() };
        Assert.Equal(HttpStatusCode.NoContent, (await uploader.Client.PutAsync($"{Uploads}/{id}", corrected.ToContent())).StatusCode);
        Assert.False(api.HasStoredFile(StorageFolders.Books, oldPdf));

        var again = await ReviewAsync(staff, id);
        Assert.Equal("Pending", again.GetProperty("status").GetString());
        Assert.Equal(9, again.GetProperty("pageCount").GetInt32());
        Assert.Equal(["Resubmitted", "Rejected", "Submitted"],
            again.GetProperty("history").EnumerateArray().Select(h => h.GetProperty("action").GetString()));
    }

    [Fact]
    public async Task Decision_about_an_outdated_version_is_refused()
    {
        var (uploader, staff) = (await api.RegisterAsync(), await StaffAsync());
        var form = await NewFormAsync(staff);
        var id = await UploadAsync(uploader, form);
        var opened = await ReviewAsync(staff, id);

        var changed = form with { Pdf = TestPdf.Create(pages: 2), RowVersion = opened.GetProperty("rowVersion").GetString() };
        Assert.Equal(HttpStatusCode.NoContent, (await uploader.Client.PutAsync($"{Uploads}/{id}", changed.ToContent())).StatusCode);
        await HttpAssert.ProblemAsync(await ApproveAsync(staff, id, opened), 409, "entity.changed");
        await HttpAssert.ProblemAsync(await uploader.Client.PutAsync($"{Uploads}/{id}", changed.ToContent()), 409, "entity.changed");

        Assert.Equal(HttpStatusCode.NoContent, (await ApproveAsync(staff, id, await ReviewAsync(staff, id))).StatusCode);
        await HttpAssert.ProblemAsync(await ApproveAsync(staff, id, await ReviewAsync(staff, id)), 409, "book.not_pending");
    }

    [Fact]
    public async Task Approved_book_is_closed_to_its_uploader_and_readers_cannot_review()
    {
        var (uploader, staff) = (await api.RegisterAsync(), await StaffAsync());
        var form = await NewFormAsync(staff);
        var id = await UploadAsync(uploader, form);
        await HttpAssert.ProblemAsync(await ApproveAsync(uploader, id, await ReviewAsync(staff, id)), 403, "auth.forbidden");

        await ApproveAsync(staff, id, await ReviewAsync(staff, id));
        await HttpAssert.ProblemAsync(await uploader.Client.PutAsync($"{Uploads}/{id}", form.ToContent()), 409, "book.not_editable");
        await HttpAssert.ProblemAsync(await uploader.Client.DeleteAsync($"{Uploads}/{id}"), 409, "book.not_editable");
    }

    [Fact]
    public async Task Suggested_author_appears_with_the_approved_book_and_is_not_repeated()
    {
        var (uploader, staff) = (await api.RegisterAsync(), await StaffAsync());
        var name = Unique("Əlisa Nicat");
        var form = await NewFormAsync(staff) with { Authors = [(null, name)] };
        var first = await UploadAsync(uploader, form);
        var second = await UploadAsync(uploader, form with { Authors = [(null, name.ToUpperInvariant())], Pdf = NewPdf() });
        Assert.Equal(0, await AuthorCountAsync(name));

        var review = await ReviewAsync(staff, first);
        var author = review.GetProperty("authors")[0];
        Assert.False(author.GetProperty("isApproved").GetBoolean());
        Assert.Equal(author.GetProperty("id").GetGuid(), (await ReviewAsync(staff, second)).GetProperty("authors")[0].GetProperty("id").GetGuid());

        await ApproveAsync(staff, first, review);
        Assert.Equal(1, await AuthorCountAsync(name));
    }

    [Fact]
    public async Task Another_users_suggestion_cannot_be_chosen_by_id()
    {
        var (uploader, other, staff) = (await api.RegisterAsync(), await api.RegisterAsync(), await StaffAsync());
        var form = await NewFormAsync(staff) with { Authors = [(null, Unique("Gizli Müəllif"))] };
        var suggestion = (await ReviewAsync(staff, await UploadAsync(uploader, form))).GetProperty("authors")[0].GetProperty("id").GetGuid();

        var response = await other.Client.PostAsync(Uploads, (form with { Authors = [(suggestion, null)] }).ToContent());
        await HttpAssert.ProblemAsync(response, 400, "book.authors_invalid");
    }

    [Fact]
    public async Task Deleting_an_upload_removes_its_files_and_unused_suggestions()
    {
        var (uploader, staff) = (await api.RegisterAsync(), await StaffAsync());
        var name = Unique("Silinən Müəllif");
        var id = await UploadAsync(uploader, await NewFormAsync(staff) with { Authors = [(null, name)] });
        var pdf = await PdfKeyAsync(id);
        Assert.True(api.HasStoredFile(StorageFolders.Books, pdf));

        Assert.Equal(HttpStatusCode.NoContent, (await uploader.Client.DeleteAsync($"{Uploads}/{id}")).StatusCode);
        Assert.False(api.HasStoredFile(StorageFolders.Books, pdf));
        await HttpAssert.ProblemAsync(await staff.Client.GetAsync($"{Manage}/books/{id}"), 404, "book.not_found");
        var authors = await staff.Client.GetFromJsonAsync<JsonElement>($"{Manage}/authors?search={Uri.EscapeDataString(name)}");
        Assert.Equal(0, authors.GetProperty("totalCount").GetInt32());
    }

    [Fact]
    public async Task Same_pdf_is_accepted_only_once()
    {
        var (first, second, staff) = (await api.RegisterAsync(), await api.RegisterAsync(), await StaffAsync());
        var form = await NewFormAsync(staff);
        var copy = form with { Title = Unique("Başqa ad") };
        var original = await UploadAsync(first, form);
        var stored = api.CountStoredFiles(StorageFolders.Books);

        await HttpAssert.ProblemAsync(await second.Client.PostAsync(Uploads, copy.ToContent()), 409, "file.pdf_duplicate");
        await HttpAssert.ProblemAsync(await first.Client.PostAsync(Uploads, copy.ToContent()), 409, "file.pdf_duplicate");
        Assert.Equal(stored, api.CountStoredFiles(StorageFolders.Books));

        await RejectAsync(staff, original);
        var accepted = await UploadAsync(second, copy);
        var version = (await first.Client.GetFromJsonAsync<JsonElement>($"{Uploads}/{original}")).GetProperty("rowVersion").GetString();
        var unchanged = form with { Pdf = null, Cover = null, RowVersion = version };
        await HttpAssert.ProblemAsync(await first.Client.PutAsync($"{Uploads}/{original}", unchanged.ToContent()), 409, "file.pdf_duplicate");
        Assert.True(api.HasStoredFile(StorageFolders.Books, await PdfKeyAsync(original)));

        Assert.Equal(HttpStatusCode.NoContent, (await second.Client.DeleteAsync($"{Uploads}/{accepted}")).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await first.Client.PutAsync($"{Uploads}/{original}", unchanged.ToContent())).StatusCode);
    }

    [Fact]
    public async Task Waiting_book_keeps_its_own_pdf_and_a_hidden_one_still_counts()
    {
        var (uploader, staff) = (await api.RegisterAsync(), await StaffAsync());
        var form = await NewFormAsync(staff);
        var id = await UploadAsync(uploader, form);
        var version = (await ReviewAsync(staff, id)).GetProperty("rowVersion").GetString();
        Assert.Equal(HttpStatusCode.NoContent, (await uploader.Client.PutAsync($"{Uploads}/{id}", (form with { RowVersion = version }).ToContent())).StatusCode);

        await ApproveAsync(staff, id, await ReviewAsync(staff, id));
        Assert.Equal(HttpStatusCode.NoContent, (await staff.Client.PostAsJsonAsync($"{Manage}/books/{id}/hide", new { reason = "Şikayət" })).StatusCode);
        await HttpAssert.ProblemAsync(await uploader.Client.PostAsync(Uploads, form.ToContent()), 409, "file.pdf_duplicate");
    }

    private static readonly byte[] Png = Convert.FromBase64String(
        "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg==");

    private sealed record BookForm(string Title, Guid CategoryId, (Guid? Id, string? Name)[] Authors)
    {
        public byte[]? Pdf { get; init; } = NewPdf();
        public byte[]? Cover { get; init; } = Png;
        public bool RightsConfirmed { get; init; } = true;
        public string? RowVersion { get; init; }

        public MultipartFormDataContent ToContent()
        {
            var form = new MultipartFormDataContent();
            void Add(string name, string? value) { if (value is not null) form.Add(new StringContent(value), name); }
            void AddFile(string name, byte[]? bytes, string type, string fileName)
            {
                if (bytes is null) return;
                form.Add(new ByteArrayContent(bytes) { Headers = { ContentType = new MediaTypeHeaderValue(type) } }, name, fileName);
            }

            Add("title", Title);
            Add("description", "Təsvir");
            Add("categoryId", CategoryId.ToString());
            Add("languageCode", "az");
            Add("publishedYear", "1999");
            Add("rightsConfirmed", RightsConfirmed ? "true" : "false");
            Add("rowVersion", RowVersion);
            for (var index = 0; index < Authors.Length; index++)
            {
                Add($"authors[{index}].id", Authors[index].Id?.ToString());
                Add($"authors[{index}].name", Authors[index].Name);
            }
            AddFile("pdf", Pdf, "application/pdf", "kitab.pdf");
            AddFile("cover", Cover, "image/png", "qabiq.png");
            return form;
        }
    }

    private static async Task<BookForm> NewFormAsync(TestUser staff)
    {
        var name = Unique("Bölmə");
        var category = await staff.Client.PostAsJsonAsync($"{Manage}/categories", new { nameAz = name, nameEn = name, icon = "feather", sortOrder = 1 });
        var author = await staff.Client.PostAsJsonAsync($"{Manage}/authors", new { fullName = Unique("Müəllif") });
        return new BookForm(Unique("Kitab"), await category.Content.ReadFromJsonAsync<Guid>(), [(await author.Content.ReadFromJsonAsync<Guid>(), null)]);
    }

    private static async Task<Guid> UploadAsync(TestUser user, BookForm form)
    {
        var response = await user.Client.PostAsync(Uploads, form.ToContent());
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return await response.Content.ReadFromJsonAsync<Guid>();
    }

    private static Task<JsonElement> ReviewAsync(TestUser staff, Guid id) => staff.Client.GetFromJsonAsync<JsonElement>($"{Manage}/books/{id}");

    private static async Task RejectAsync(TestUser staff, Guid id)
    {
        var rowVersion = (await ReviewAsync(staff, id)).GetProperty("rowVersion").GetString();
        var response = await staff.Client.PostAsJsonAsync($"{Manage}/books/{id}/reject", new { reason = "Səbəb", rowVersion });
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    private static Task<HttpResponseMessage> ApproveAsync(TestUser staff, Guid id, JsonElement reviewed) =>
        staff.Client.PostAsJsonAsync($"{Manage}/books/{id}/approve", new { rowVersion = reviewed.GetProperty("rowVersion").GetString() });

    private Task<int> PublicCountAsync(string title) => CountAsync("books", title);

    private Task<int> AuthorCountAsync(string name) => CountAsync("authors", name);

    private async Task<int> CountAsync(string list, string search)
    {
        var page = await api.CreateClient().GetFromJsonAsync<JsonElement>($"/api/v1/{list}?search={Uri.EscapeDataString(search)}");
        return page.GetProperty("totalCount").GetInt32();
    }

    private async Task<string> PdfKeyAsync(Guid id)
    {
        await using var scope = api.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<LiberDbContext>().Books.Where(b => b.Id == id).Select(b => b.PdfKey).SingleAsync();
    }
}
