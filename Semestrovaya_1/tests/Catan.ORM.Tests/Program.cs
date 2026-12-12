using Catan.Data;
using Catan.Models;
using Npgsql;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Catan.ORM.Tests;

[TestClass]
public class RepositoryTests
{
    [TestMethod]
    public void Repository_ReadsTableAttribute()
    {
        Assert.AreEqual("articles", Repository<Article>.Table);
        Assert.AreEqual("resources", Repository<Resource>.Table);
    }

    [TestMethod]
    public void Column_QuotesColumnName()
    {
        Assert.AreEqual("\"title\"", Repository<Article>.Column("Title"));
    }

    [TestMethod]
    public async Task Repository_CreatesReadsUpdatesAndDeletesRecord()
    {
        string? connection = Environment.GetEnvironmentVariable("CATAN_TEST_DB");
        if (string.IsNullOrWhiteSpace(connection))
        {
            Assert.Inconclusive("Укажите CATAN_TEST_DB для отдельной тестовой базы.");
            return;
        }
        await using NpgsqlDataSource db = NpgsqlDataSource.Create(connection);
        Repository<Article> repository = new Repository<Article>(db);
        Article article = new Article
        {
            Title = "Test ' ; --",
            Slug = "test-" + Guid.NewGuid().ToString("N"),
            Body = "<script>alert(1)</script>",
            Category = "Test"
        };
        try
        {
            await repository.Save(article);
            Assert.IsTrue(article.Id > 0);
            Article? saved = await repository.Find(article.Id);
            Assert.IsNotNull(saved);
            Assert.AreEqual(article.Title, saved.Title);

            article.Title = "Updated";
            await repository.Save(article);
            Assert.AreEqual("Updated", (await repository.Find(article.Id))!.Title);

            List<Article> all = await repository.All();
            Assert.IsTrue(all.Exists(item => item.Id == article.Id));
            Assert.IsTrue(await repository.Delete(article.Id));
            Assert.IsNull(await repository.Find(article.Id));
        }
        finally
        {
            if (article.Id > 0)
                await repository.Delete(article.Id);
        }
    }
}
