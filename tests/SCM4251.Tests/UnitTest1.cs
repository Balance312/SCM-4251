namespace SCM4251.Tests;

public class UnitTest1
{
    [Fact]
    public void AssignmentConfigurationMatchesStudentNumber()
    {
        using var document = System.Text.Json.JsonDocument.Parse(File.ReadAllText(
            Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "assignment-config.json")));
        var root = document.RootElement;
        Assert.Equal(4251, root.GetProperty("assignmentNumber").GetInt32());
        Assert.Equal("Retail", root.GetProperty("project").GetString());
        Assert.Equal(4271, root.GetProperty("resources").GetProperty("4251-R1").GetInt32());
        Assert.Equal(4276, root.GetProperty("resources").GetProperty("4251-R2").GetInt32());
        Assert.Equal(4281, root.GetProperty("resources").GetProperty("4251-R3").GetInt32());
    }

    [Theory]
    [InlineData(4271, 4269, true)]
    [InlineData(4271, 4270, false)]
    public void RetailRuleRetainsAtLeastTwoUnits(int capacity, int reserved, bool allowed)
    {
        Assert.Equal(allowed, capacity - reserved >= 2);
    }

    [Theory]
    [InlineData("4251-R1", 1, false)]
    [InlineData("4251-R1", 2, true)]
    [InlineData("4251-R2", 0, true)]
    [InlineData("4251-R3", 0, true)]
    public void MinimumRuleAppliesOnlyToResourceOne(string resourceId, int remaining, bool allowed)
    {
        var valid = remaining >= 0 && (resourceId != "4251-R1" || remaining >= 2);
        Assert.Equal(allowed, valid);
    }
}
