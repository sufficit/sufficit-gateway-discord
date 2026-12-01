using Sufficit.Gateway.Discord.Attention;
using Sufficit.Gateway.Discord.Models;

namespace Sufficit.Gateway.Discord.Tests;

public sealed class DiscordAttentionClassifierTests
{
    private static readonly HashSet<string> Watched = ["1"];
    private static readonly DiscordUser Owner = new("1", "owner");
    private static readonly DiscordUser Ana = new("7", "ana");

    private static DiscordMessage Message(DiscordUser author, IReadOnlyList<DiscordUser>? mentions = null,
        DiscordMessage? answers = null, bool everyone = false) =>
        new("50", "5", author, "text", GuildId: "100", Mentions: mentions, MentionEveryone: everyone,
            ReferencedMessage: answers);

    [Fact]
    public void Mention_of_a_watched_person_counts_once()
    {
        var found = DiscordAttentionClassifier.Classify(Message(Ana, [Owner, Owner]), Watched);
        var attention = Assert.Single(found);
        Assert.Equal(DiscordAttentionKind.Mention, attention.Kind);
        Assert.Equal("1", attention.UserId);
    }

    [Fact]
    public void Reply_is_recognised_with_and_without_the_ping()
    {
        var original = new DiscordMessage("40", "5", Owner);
        Assert.Equal(DiscordAttentionKind.Reply,
            Assert.Single(DiscordAttentionClassifier.Classify(Message(Ana, [Owner], original), Watched)).Kind);
        Assert.Equal(DiscordAttentionKind.Reply,
            Assert.Single(DiscordAttentionClassifier.Classify(Message(Ana, [], original), Watched)).Kind);
    }

    [Fact]
    public void Bots_the_person_themselves_everyone_and_strangers_do_not_count()
    {
        Assert.Empty(DiscordAttentionClassifier.Classify(Message(new DiscordUser("9", Bot: true), [Owner]), Watched));
        Assert.Empty(DiscordAttentionClassifier.Classify(Message(Owner, [Owner]), Watched));
        Assert.Empty(DiscordAttentionClassifier.Classify(Message(Ana, everyone: true), Watched));
        Assert.Empty(DiscordAttentionClassifier.Classify(Message(Ana, [new DiscordUser("8")]), Watched));
        Assert.Empty(DiscordAttentionClassifier.Classify(Message(Owner, [], new DiscordMessage("40", "5", Owner)), Watched));
    }

    [Fact]
    public void Direct_message_to_the_bot_counts_for_its_author()
    {
        var attention = Assert.Single(DiscordAttentionClassifier.Classify(
            new DiscordMessage("50", "5", Ana, "hello"), Watched, directChannel: true));
        Assert.Equal(DiscordAttentionKind.DirectMessage, attention.Kind);
        Assert.Equal("7", attention.UserId);
    }
}
