using QuestPDF.Drawing;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace RedAnts.Ticketing.Features.Tickets.Infrastructure;

public sealed class MatchTicketPdfRenderer : IMatchTicketPdf
{
    private const string Font = "Poppins";
    private const string Red = "#AA253B";
    private const string Ink = "#14171A";
    private const string Muted = "#6B7280";
    private const string Rule = "#D8DCE1";
    private const string CardBg = "#FAFBFC";

    private static readonly string[] Notes =
    [
        "Dieses Ticket ist nur mit dem aufgedruckten QR-Code gültig und berechtigt zu einem einmaligen Eintritt.",
        "Der QR-Code wird am Eingang gescannt. Bitte das Ticket ausgedruckt oder auf dem Handy bereithalten.",
        "Bei Verschiebung des Spiels behält das Ticket für das Nachholspiel seine Gültigkeit.",
        "Mit dem Betreten der Halle gilt die Hausordnung; Foto- und Filmaufnahmen können veröffentlicht werden."
    ];

    private static readonly Lazy<bool> Fonts = new(RegisterFonts);

    public byte[] Render(MatchTicketPdfModel model)
    {
        _ = Fonts.Value;
        var home = Shared(model.HomeLogo);
        var away = Shared(model.AwayLogo);
        return Document.Create(doc =>
        {
            foreach (var ticket in model.Pages)
                doc.Page(page => Compose(page, model, ticket, home, away));
        }).GeneratePdf();
    }

    private static Image? Shared(byte[]? bytes) => bytes is null ? null : Image.FromBinaryData(bytes);

    private static void Compose(PageDescriptor page, MatchTicketPdfModel model, MatchTicketPage ticket, Image? home, Image? away)
    {
        page.Size(PageSizes.A4);
        page.Margin(20, Unit.Millimetre);
        page.PageColor(Colors.White);
        page.DefaultTextStyle(t => t.FontFamily(Font).FontSize(11).FontColor(Ink));

        page.Content().Column(col =>
        {
            col.Item().PaddingBottom(9).BorderBottom(2.25f).BorderColor(Red).Row(row =>
            {
                row.RelativeItem().Column(head =>
                {
                    head.Item().Text(model.Kicker).FontSize(8).Bold().FontColor(Red).LetterSpacing(0.37f);
                    head.Item().PaddingTop(5).Text(model.HomeTeam.ToUpperInvariant()).FontSize(16).Bold().LineHeight(1.25f);
                    head.Item().PaddingTop(3).Text($"vs. {model.Opponent}").FontSize(14).Bold().FontColor(Red);
                });
                row.ConstantItem(away is null ? 128 : 166)
                    .AlignRight().AlignMiddle().Element(cell => Logos(cell, home, away));
            });

            col.Item().PaddingTop(12).PaddingBottom(10).BorderBottom(0.75f).BorderColor(Rule).Column(facts =>
            {
                Fact(facts, "DATUM", model.DateText);
                if (model.TimeText is { } time) Fact(facts, "ANSPIEL", time);
                if (model.VenueName is { } venue) Fact(facts, "HALLE", venue);
            });

            col.Item().PaddingTop(12).PaddingBottom(12).BorderBottom(0.75f).BorderColor(Rule).Row(row =>
            {
                row.RelativeItem(63).PaddingRight(14).Column(left =>
                {
                    left.Item().Text("DEIN TICKET").FontSize(8).Bold().FontColor(Red).LetterSpacing(0.37f);
                    Fact(left, "KATEGORIE", ticket.CategoryLabel);
                    Fact(left, "PLATZ", model.SeatText);
                    Fact(left, "PREIS", ticket.PriceText);
                });
                row.RelativeItem(37).Border(1).BorderColor(Rule).Background(CardBg).Padding(10).Column(card =>
                {
                    card.Item().AlignCenter().Text("EINTRITTSCODE").FontSize(7).Bold().FontColor(Muted).LetterSpacing(0.28f);
                    card.Item().PaddingTop(8).AlignCenter().Width(38, Unit.Millimetre).Image(ticket.QrPng);
                    card.Item().PaddingTop(6).AlignCenter().Text(ticket.TicketRef).FontSize(9).Bold().LetterSpacing(0.12f);
                    card.Item().PaddingTop(2).AlignCenter().Text("Am Eingang scannen lassen").FontSize(7).FontColor(Muted);
                });
            });

            col.Item().PaddingTop(12).Column(notes =>
            {
                notes.Item().Text("WICHTIG").FontSize(8).Bold().FontColor(Muted).LetterSpacing(0.37f);
                foreach (var note in Notes)
                    notes.Item().PaddingTop(4).Row(line =>
                    {
                        line.ConstantItem(14).Text("–").FontSize(9).FontColor(Red);
                        line.RelativeItem().Text(note).FontSize(9).LineHeight(1.35f);
                    });
            });
        });

        page.Footer().PaddingTop(10).BorderTop(0.75f).BorderColor(Rule).PaddingTop(6)
            .Text("Red Ants Rychenberg Winterthur   ·   redants.ch   ·   tickets@redants.ch")
            .FontSize(8).FontColor(Muted);
    }

    private static void Fact(ColumnDescriptor col, string label, string value)
    {
        col.Item().PaddingTop(7).Text(label).FontSize(7).Bold().FontColor(Muted).LetterSpacing(0.28f);
        col.Item().PaddingTop(1).Text(value).FontSize(11);
    }

    private static void Logos(IContainer cell, Image? home, Image? away)
    {
        if (home is null && away is null) return;
        if (away is null)
        {
            cell.Height(28, Unit.Millimetre).AlignRight().Image(home!).FitArea();
            return;
        }

        cell.Row(row =>
        {
            if (home is not null)
                row.RelativeItem().Height(24, Unit.Millimetre).Image(home).FitArea();
            row.ConstantItem(20).AlignCenter().AlignMiddle().Text("vs").FontSize(10).Bold().FontColor(Muted);
            row.RelativeItem().Height(24, Unit.Millimetre).Image(away).FitArea();
        });
    }

    private static bool RegisterFonts()
    {
        var assembly = typeof(MatchTicketPdfRenderer).Assembly;
        foreach (var file in new[] { "Poppins-Regular.ttf", "Poppins-Bold.ttf" })
        {
            var name = Array.Find(assembly.GetManifestResourceNames(), n => n.EndsWith(file, StringComparison.OrdinalIgnoreCase));
            if (name is null) continue;
            using var stream = assembly.GetManifestResourceStream(name)!;
            FontManager.RegisterFont(stream);
        }
        return true;
    }
}
