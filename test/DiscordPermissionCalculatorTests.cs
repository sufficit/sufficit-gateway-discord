using Sufficit.Gateway.Discord.Models;
using Sufficit.Gateway.Discord.Permissions;

namespace Sufficit.Gateway.Discord.Tests;

public sealed class DiscordPermissionCalculatorTests
{
    private static readonly DiscordGuild Guild = new("100", "Company", OwnerId: "1", Roles:
    [
        new DiscordRole("100", "@everyone", "1024"),
        new DiscordRole("200", "admin", "8"),
        new DiscordRole("300", "manager", "32"),
        new DiscordRole("400", "broken", "not-a-number"),
    ]);

    private static DiscordGuildMember Member(string id, params string[] roles) => new(new DiscordUser(id), Roles: roles);

    [Fact]
    public void Owner_manages_without_any_role() => Assert.True(DiscordPermissionCalculator.ManagesGuild(Guild, Member("1")));

    [Theory]
    [InlineData("200", true)]
    [InlineData("300", true)]
    [InlineData("400", false)]
    [InlineData("999", false)]
    public void Role_decides_for_everyone_else(string role, bool expected) =>
        Assert.Equal(expected, DiscordPermissionCalculator.ManagesGuild(Guild, Member("2", role)));

    [Fact]
    public void Member_without_roles_gets_only_the_everyone_role()
    {
        var permissions = DiscordPermissionCalculator.Compute(Guild, Member("2"));
        Assert.Equal(1024UL, (ulong)permissions);
        Assert.False(DiscordPermissionCalculator.ManagesGuild(Guild, Member("2")));
    }
}
