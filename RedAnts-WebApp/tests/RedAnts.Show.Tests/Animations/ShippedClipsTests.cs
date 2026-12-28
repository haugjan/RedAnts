using RedAnts.Show.Domain;
using RedAnts.Show.Features.Animations.Infrastructure;
using Xunit;

namespace RedAnts.Show.Tests.Animations;

// Guards the clips that actually ship. Whether a clip needs a player is read out of its markup,
// so an edit that drops a player element silently changes what the backoffice offers; these
// tests make that change fail here instead of on a matchday.
public class ShippedClipsTests
{
    static readonly IReadOnlyList<AnimationTemplate> Shipped = new EmbeddedAnimationTemplates().All();

    static AnimationClip Clip(string id) =>
        AnimationClips.Find(Shipped, id) ?? throw new InvalidOperationException($"Der Clip {id} fehlt im Paket");

    // «tor» faellt in dem Moment, in dem das Tor faellt: da steht noch nicht fest, wer
    // getroffen hat. Die Spielerin kommt danach mit «tor-heim». Powerplay und Boxplay
    // sagen, was aus einer Strafe folgt, und zeigen darum auch niemanden.
    [Theory]
    [InlineData("tor")]
    [InlineData("powerplay")]
    [InlineData("boxplay")]
    [InlineData("eigentor")]
    [InlineData("noise")]
    [InlineData("gastro")]
    [InlineData("gewinnspiel")]
    [InlineData("timeout-heim")]
    [InlineData("timeout-gast")]
    public void A_clip_that_belongs_to_nobody_speaks_for_the_club(string id)
    {
        Assert.True(Clip(id).Team);
    }

    [Theory]
    [InlineData("tor-heim")]
    [InlineData("assist")]
    [InlineData("assist-gast")]
    [InlineData("bigsave")]
    [InlineData("bp-heim")]
    [InlineData("strafe-heim")]
    [InlineData("six-heim")]
    [InlineData("kader-heim")]
    [InlineData("gegentor")]
    [InlineData("werbung")]
    [InlineData("bp-gast")]
    [InlineData("strafe-gast")]
    [InlineData("six-gast")]
    [InlineData("kader-gast")]
    public void A_clip_about_a_person_needs_a_player(string id)
    {
        Assert.False(Clip(id).Team);
    }

    [Theory]
    [InlineData("gegentor", false)]
    [InlineData("assist-gast", false)]
    [InlineData("strafe-gast", false)]
    [InlineData("tor-heim", true)]
    [InlineData("strafe-heim", true)]
    [InlineData("timeout-heim", true)]
    [InlineData("timeout-gast", false)]
    public void Every_clip_knows_which_side_it_belongs_to(string id, bool home)
    {
        Assert.Equal(home, Clip(id).Home);
    }

    // Die Wand laeuft in zwei Hoehen. Welche eine Vorlage will, steht in ihrem Kopf, damit die
    // Vorschau im Backoffice denselben Ausschnitt zeigt wie die Halle und nicht oben und unten
    // etwas wegschneidet.
    [Theory]
    [InlineData("tor", AnimationClip.FullHeight)]
    [InlineData("noise", AnimationClip.FullHeight)]
    [InlineData("bp-heim", AnimationClip.FullHeight)]
    [InlineData("six-heim", AnimationClip.FullHeight)]
    [InlineData("gewinnspiel", AnimationClip.FullHeight)]
    [InlineData("timeout-heim", AnimationClip.FullHeight)]
    [InlineData("timeout-gast", AnimationClip.FullHeight)]
    [InlineData("tor-heim", AnimationClip.WallHeight)]
    [InlineData("strafe-heim", AnimationClip.WallHeight)]
    [InlineData("kader-heim", AnimationClip.WallHeight)]
    [InlineData("gegentor", AnimationClip.WallHeight)]
    [InlineData("werbung", AnimationClip.WallHeight)]
    public void Every_clip_says_how_high_its_wall_is(string id, int height)
    {
        Assert.Equal(height, Clip(id).Height);
    }

    // Die Seite sagt es zweimal: im Kopf fuer das Backoffice, das die Vorschau danach formt,
    // und im Aufruf fuer die Zeichnung und fuer den Agenten. Laufen die beiden auseinander,
    // zeigt die Vorschau etwas anderes als die Halle.
    [Fact]
    public void The_declared_height_matches_what_the_page_draws_with()
    {
        var auseinander = Shipped
            .Where(template => template.IsClip)
            .Select(template => (template.Name,
                Kopf: AnimationClip.Parse(template).Height,
                Gezeichnet: template.Content.Contains("mitScoreboard: true")
                    ? AnimationClip.WallHeight
                    : AnimationClip.FullHeight))
            .Where(x => x.Kopf != x.Gezeichnet)
            .ToList();

        Assert.Empty(auseinander);
    }

    [Fact]
    public void Every_shipped_clip_carries_a_title()
    {
        var nameless = AnimationClips.From(Shipped).Where(clip => clip.Label == clip.Id).Select(clip => clip.Id).ToList();

        Assert.Empty(nameless);
    }
}
