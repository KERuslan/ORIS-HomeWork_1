using Catan.Core;
using Catan.Controllers;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Catan.Framework.Tests;

[TestClass]
public class FrameworkTests
{
    [TestMethod]
    public void ParseForm_DecodesUnicodeAndSpaces()
    {
        string body = "name=%D0%9A%D0%B0%D1%82%D0%B0%D0%BD+%D0%BE%D1%81%D1%82%D1%80%D0%BE%D0%B2";
        var form = Request.ParseForm(body);
        Assert.AreEqual("Катан остров", form["name"]);
    }

    [TestMethod]
    public void ParseForm_UsesLastDuplicateField()
    {
        Assert.AreEqual("2", Request.ParseForm("a=1&a=2")["a"]);
    }

    [TestMethod]
    public void SafeFile_DeniesParentDirectory()
    {
        string root = Path.Combine(Path.GetTempPath(), "catan-static");
        Assert.IsNull(HttpServer.SafeFile(root, "../secret.txt"));
        Assert.IsNull(HttpServer.SafeFile(root, "../catan-static-secret/file"));
    }

    [TestMethod]
    public void SafeFile_AllowsAssetsInRoot()
    {
        string root = Path.Combine(Path.GetTempPath(), "catan-static");
        Assert.IsNotNull(HttpServer.SafeFile(root, "assets/a.svg"));
    }

    [TestMethod]
    public void Hash_UsesDifferentSalt()
    {
        Assert.AreNotEqual(Sessions.Hash("secret"), Sessions.Hash("secret"));
    }

    [TestMethod]
    public void Verify_ChecksCorrectPassword()
    {
        string hash = Sessions.Hash("correct");
        Assert.IsTrue(Sessions.Verify("correct", hash));
        Assert.IsFalse(Sessions.Verify("wrong", hash));
    }

    [TestMethod]
    public void Login_InvalidatesOldSession()
    {
        Sessions sessions = new Sessions();
        Session old = sessions.Get(null);
        Session logged = sessions.Login(old, "admin");
        Assert.AreEqual("admin", sessions.Get(logged.Token).Login);
        Assert.IsNull(sessions.Get(old.Token).Login);
    }

    [TestMethod]
    public void Validation_ChecksNameAndSlug()
    {
        Assert.IsTrue(Validation.ValidName("Морской Кот"));
        Assert.IsFalse(Validation.ValidName("<script>"));
        Assert.IsTrue(Validation.ValidSlug("first-settlement"));
        Assert.IsFalse(Validation.ValidSlug("../invalid"));
    }

    [TestMethod]
    public async Task Server_ContinuesAfterErrorsAndDisconnects()
    {
        await ServerLifetimeTests.RunAsync();
    }
}
