using RedAnts.Show.Agent.Animations;
using RedAnts.Show.Agent.Cloud;
using Microsoft.Extensions.Logging.Abstractions;

namespace RedAnts.Show.Agent.Tests;

// Screen und Bande zu einem Bild: geprüft am echten Material des Vereins. Liegt der Ordner
// nicht da, überspringt der Test sich selbst, damit er auf einem Bauserver nicht scheitert.
public class MediaPairTests
{
    static readonly string Ordner =
        @"C:\Users\Jan.Haug\Red Ants Rychenberg Winterthur\Win4 - General\RA_WIN4_LED_Screen";

    static readonly HallShape Stratos = new(new HallDevices(
        LedWidth: 1024, LedHeight: 576, LedSignalHeight: 576,
        BandWidth: 2304, BandHeight: 192, BandStrips: 4));

    static string? Datei(string unterordner, string name)
    {
        var pfad = Path.Combine(Ordner, unterordner, name);
        return File.Exists(pfad) ? pfad : null;
    }

    [Fact]
    public void Two_pictures_make_one_still_of_the_hall()
    {
        var screen = Datei("RA_26-27_WIN4_Screen_1024x576", "RA_26-27_WIN4_Screen_1024x576_ochsner_sport.png");
        var band = Datei("RA_26-27_WIN4_LED-Banden_4608x192", "RA_26-27_WIN4_LED-Bande_4608x192_Ochsner_Sport.png");
        if (screen is null || band is null) return;

        var frame = MediaPairs.Still(screen, band, Stratos);

        Assert.Equal(2304, frame.Width);
        Assert.Equal(1344, frame.Height);
        Assert.Equal(2304 * 1344 * 3 / 2, frame.Data.Length);
    }

    // Rechts neben dem Screen bleibt es schwarz, unten steht die Bande: beides geprüft am
    // Luma-Wert, denn 16 ist Schwarz und alles darüber ist Bild.
    [Fact]
    public void The_screen_sits_top_left_and_the_band_underneath()
    {
        var screen = Datei("RA_26-27_WIN4_Screen_1024x576", "RA_26-27_WIN4_Screen_1024x576_ochsner_sport.png");
        var band = Datei("RA_26-27_WIN4_LED-Banden_4608x192", "RA_26-27_WIN4_LED-Bande_4608x192_Ochsner_Sport.png");
        if (screen is null || band is null) return;

        var frame = MediaPairs.Still(screen, band, Stratos);

        Assert.True(Helligkeit(frame, 0, 0, 1024, 576) > 20, "der Screen oben links ist leer");
        Assert.True(Helligkeit(frame, 1100, 0, 1200, 576) < 17, "rechts vom Screen ist es nicht schwarz");
        Assert.True(Helligkeit(frame, 0, 576, 2304, 768) > 20, "die Bande unten ist leer");
    }

    static double Helligkeit(NdiFrame frame, int x, int y, int breit, int hoch)
    {
        double summe = 0;
        for (var zeile = y; zeile < y + hoch; zeile++)
            for (var spalte = x; spalte < x + breit; spalte++)
                summe += frame.Data[zeile * frame.Width + spalte];
        return summe / (breit * (double)hoch);
    }

    [Fact]
    public void A_screen_without_a_band_keeps_the_lower_part_black()
    {
        var screen = Datei("RA_26-27_WIN4_Screen_1024x576", "RA_26-27_WIN4_Screen_1024x576_ochsner_sport.png");
        if (screen is null) return;

        var frame = MediaPairs.Still(screen, null, Stratos);

        Assert.True(Helligkeit(frame, 0, 576, 2304, 768) < 17, "unten steht etwas, obwohl keine Bande da ist");
    }

    // Beim Aufräumen zählt, zu welchem Medium eine Datei gehört, nicht mit welcher Bande sie
    // zusammengelegt wurde: sonst löscht der Vorlauf, was eine Taste eben erst gebaut hat.
    [Fact]
    public void A_composed_file_says_which_medium_it_belongs_to()
    {
        Assert.True(MediaPairs.Belongs("fp-screen+fp-bande+2304x1344.mp4", "fp-screen"));
        Assert.True(MediaPairs.Belongs("fp-screen+ohne+2304x1344.png", "fp-screen"));
        Assert.False(MediaPairs.Belongs("fp-screen+fp-bande+2304x1344.mp4", "fp-bande"));
        Assert.False(MediaPairs.Belongs("kempa+kempa-bande+2304x1344.mp4", "kempa-bande"));
    }

    [Fact]
    public void A_clip_and_a_picture_become_one_clip_of_the_hall()
    {
        if (!OperatingSystem.IsWindows()) return;
        var screen = Datei("RA_26-27_WIN4_Screen_1024x576", "RA_26-27_WIN4_Screen_1024x576_update_fitness_20s.mp4");
        var band = Datei("RA_26-27_WIN4_LED-Banden_4608x192", "RA_26-27_WIN4_LED-Bande_4608x192_update_fitness.png");
        if (screen is null || band is null) return;

        var ziel = Path.Combine(Path.GetTempPath(), "redants-paar-" + Guid.NewGuid().ToString("N") + ".mp4");
        try
        {
            new MediaPairs(new PayloadStore(NullLogger<PayloadStore>.Instance), null!, NullLogger<MediaPairs>.Instance)
                .Compose(ziel, null, screen, band, null, Stratos);

            Assert.True(File.Exists(ziel));
            using var reader = new ClipReader(ziel);
            Assert.Equal(2304, reader.Width);
            Assert.Equal(1344, reader.Height);
        }
        finally { if (File.Exists(ziel)) File.Delete(ziel); }
    }
}
