using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Conduit.Features.Articles;
using Conduit.IntegrationTests.Features.Users;
using Xunit;

namespace Conduit.IntegrationTests.Features.Articles;

public class EditTests : SliceFixture
{
    [Fact]
    public async Task Expect_Edit_Article()
    {
        var createCommand = new Create.Command(
            new Create.ArticleData
            {
                Title = "Test article dsergiu77",
                Description = "Description of the test article",
                Body = "Body of the test article",
                TagList = ["tag1", "tag2"],
            }
        );

        var createdArticle = await ArticleHelpers.CreateArticle(this, createCommand);

        var command = new Edit.Command(
            new(
                new Edit.ArticleData
                {
                    Title = "Updated " + createdArticle.Title,
                    Description = "Updated " + createdArticle.Description,
                    Body = "Updated " + createdArticle.Body,
                    TagList = [createdArticle.TagList[1], "tag3"],
                }
            ),
            createdArticle.Slug ?? throw new InvalidOperationException()
        );

        var dbContext = GetDbContext();

        var articleEditHandler = new Edit.Handler(
            dbContext,
            new StubCurrentUserAccessor(UserHelpers.DefaultUserName)
        );
        var edited = await articleEditHandler.Handle(
            command,
            new System.Threading.CancellationToken()
        );

        Assert.NotNull(edited);
        Assert.Equal(edited.Article.Title, command.Model.Article.Title);
        Assert.Equal(edited.Article.TagList.Count, command.Model.Article.TagList?.Count() ?? 0);
        // use assert Contains because we do not know the order in which the tags are saved/retrieved
        Assert.Contains(edited.Article.TagList[0], command.Model.Article.TagList ?? []);
        Assert.Contains(edited.Article.TagList[1], command.Model.Article.TagList ?? []);
    }

    [Fact]
    public async Task Expect_Edit_Article_With_Spaces_Only_Title_Is_Rejected()
    {
        using var factory = new ApiFactory();
        using var client = await CreateSignedInClientAsync(factory);
        var slug = await CreateSampleArticleAsync(client);

        using var response = await client.PutAsync(
            "/api/articles/" + slug,
            Json("""{"article":{"title":"   "}}""")
        );

        await AssertBlankTitleResponseAsync(response);
    }

    [Fact]
    public async Task Expect_Edit_Article_With_Tab_Only_Title_Is_Rejected()
    {
        using var factory = new ApiFactory();
        using var client = await CreateSignedInClientAsync(factory);
        var slug = await CreateSampleArticleAsync(client);

        using var response = await client.PutAsync(
            "/api/articles/" + slug,
            Json("""{"article":{"title":"\t"}}""")
        );

        await AssertBlankTitleResponseAsync(response);
    }

    [Fact]
    public async Task Expect_Rejected_Whitespace_Title_Edit_Leaves_Article_Unchanged()
    {
        using var factory = new ApiFactory();
        using var client = await CreateSignedInClientAsync(factory);
        var slug = await CreateSampleArticleAsync(client);
        var before = await ReadArticleAsync(client, slug);

        using var response = await client.PutAsync(
            "/api/articles/" + slug,
            Json("""{"article":{"title":"   "}}""")
        );

        var after = await ReadArticleAsync(client, slug);
        Assert.Equal("Sample Article", after.Title);
        Assert.Equal(before.Title, after.Title);
        Assert.Equal(before.Slug, after.Slug);
        Assert.Equal(before.UpdatedAt, after.UpdatedAt);
    }

    private static StringContent Json(string value) =>
        new(value, Encoding.UTF8, "application/json");

    private static async Task<HttpClient> CreateSignedInClientAsync(ApiFactory factory)
    {
        var client = factory.CreateClient();
        using var register = await client.PostAsync(
            "/api/users",
            Json(
                """{"user":{"username":"author","email":"author@example.com","password":"password"}}"""
            )
        );
        register.EnsureSuccessStatusCode();
        using var user = JsonDocument.Parse(await register.Content.ReadAsStringAsync());
        client.DefaultRequestHeaders.Add(
            "Authorization",
            "Token " + user.RootElement.GetProperty("user").GetProperty("token").GetString()
        );
        return client;
    }

    private static async Task<string> CreateSampleArticleAsync(HttpClient client)
    {
        using var created = await client.PostAsync(
            "/api/articles",
            Json(
                """{"article":{"title":"Sample Article","description":"description","body":"body"}}"""
            )
        );
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        using var document = JsonDocument.Parse(await created.Content.ReadAsStringAsync());
        return document.RootElement.GetProperty("article").GetProperty("slug").GetString()
            ?? throw new InvalidOperationException();
    }

    private static async Task<(string Title, string Slug, string UpdatedAt)> ReadArticleAsync(
        HttpClient client,
        string slug
    )
    {
        using var response = await client.GetAsync("/api/articles/" + slug);
        response.EnsureSuccessStatusCode();
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var article = document.RootElement.GetProperty("article");
        return (
            article.GetProperty("title").GetString() ?? throw new InvalidOperationException(),
            article.GetProperty("slug").GetString() ?? throw new InvalidOperationException(),
            article.GetProperty("updatedAt").GetString() ?? throw new InvalidOperationException()
        );
    }

    private static async Task AssertBlankTitleResponseAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var title = document.RootElement.GetProperty("errors").GetProperty("title");
        Assert.Equal("can't be blank", Assert.Single(title.EnumerateArray()).GetString());
    }
}
