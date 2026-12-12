using Catan.Core;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Catan.HtmlTemplating.Tests;

[TestClass]
public class TemplateTests
{
    private readonly TemplateEngine engine = new TemplateEngine();

    [TestMethod]
    public void Render_EncodesUserText()
    {
        string template = "{{Name}}";
        var model = new { Name = "<script>&\"" };
        string result = engine.Render(template, model);
        Assert.AreEqual("&lt;script&gt;&amp;&quot;", result);
    }

    [TestMethod]
    public void Render_InsertsTrustedHtml()
    {
        string result = engine.Render("{{{Body}}}", new { Body = "<main>ok</main>" });
        Assert.AreEqual("<main>ok</main>", result);
    }

    [TestMethod]
    public void Render_UsesElseForFalseCondition()
    {
        string result = engine.Render("{{#if Ok}}yes{{else}}no{{/if}}", new { Ok = false });
        Assert.AreEqual("no", result);
    }

    [TestMethod]
    public void Render_HandlesNestedBlocksAndRootModel()
    {
        string template = "{{#each Rows}}{{root.Title}}:{{#if Yes}}{{Name}}{{else}}other{{/if}};{{/each}}";
        var model = new { Title = "A", Rows = new[]
        {
            new { Name = "one", Yes = true },
            new { Name = "two", Yes = false }
        }};
        string result = engine.Render(template, model);
        Assert.AreEqual("A:one;A:other;", result);
    }

    [TestMethod]
    public void Render_HandlesEmptyLoop()
    {
        string result = engine.Render("{{#each Rows}}x{{/each}}", new { Rows = Array.Empty<object>() });
        Assert.AreEqual("", result);
    }

    [TestMethod]
    public void Render_RejectsUnclosedBlock()
    {
        Assert.ThrowsException<FormatException>(() => engine.Render("{{#if Yes}}x", new { Yes = true }));
    }

    [TestMethod]
    public void Render_RejectsMismatchedBlock()
    {
        Assert.ThrowsException<FormatException>(() => engine.Render("{{#if Yes}}x{{/each}}", new { Yes = true }));
    }

    [TestMethod]
    public void Render_ReturnsEmptyTextForMissingProperty()
    {
        Assert.AreEqual("", engine.Render("{{Absent}}", new { }));
    }
}
