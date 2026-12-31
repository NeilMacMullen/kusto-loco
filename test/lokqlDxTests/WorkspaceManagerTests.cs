using LokqlDx;

namespace lokqlDxTests;

public class WorkspaceManagerTests
{
    [Fact]
    public void SaveAndLoadReportSuccessForAWorkspace()
    {
        var path = Path.GetTempFileName();
        try
        {
            var manager = new WorkspaceManager();
            Assert.True(manager.Save(path, new Workspace { Description = "Test workspace" }));
            Assert.True(manager.Load(path));
            Assert.Equal("Test workspace", manager.Workspace.Description);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void FailedAndNewWorkspacesAreNotReportedAsSuccessful()
    {
        var path = Path.GetTempFileName();
        try
        {
            var manager = new WorkspaceManager();
            Assert.False(manager.Save(Path.Combine(path, "missing.lokql"), new Workspace()));
            Assert.False(manager.Load(Path.Combine(path, "missing.lokql")));
            File.WriteAllText(path, "null");
            Assert.False(manager.Load(path));
            Assert.False(manager.Load(string.Empty));
        }
        finally
        {
            File.Delete(path);
        }
    }
}
