using Olympus.Core.Entities;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace Olympus.Web.Services;

public class QuestPdfSadDuszyService : ISadDuszyPdfService
{
    public byte[] GenerujAktSadu(NicZycia nic)
    {
        var przeznaczenieOpis = nic.Przeznaczenie switch
        {
            PrzeznaczenieDuszy.Elizjum => "ELIZJUM (Pola Szczęśliwych — nagroda za pobożność i cnoty)",
            PrzeznaczenieDuszy.LakiAsfodelowe => "ŁĄKI ASFODELOWE (Kraina cieni — życie bez wielkich zasług i win)",
            PrzeznaczenieDuszy.Tartar => "TARTAR (Otchłań wiecznej kary za pychę i gniew bogów)",
            _ => "Oczekuje na werdykt"
        };

        var liczbaModlitw = nic.Smiertelnik.Modlitwy.Count;
        var zaakceptowane = nic.Smiertelnik.Modlitwy.Count(m => m.Status == StatusModlitwy.Zaakceptowana);
        var ukarane = nic.Smiertelnik.Modlitwy.Count(m => m.Status == StatusModlitwy.Ukarana);

        var dokument = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(2, Unit.Centimetre);
                page.PageColor(Colors.White);
                page.DefaultTextStyle(x => x.FontSize(11).FontColor(Colors.Black));

                page.Header().BorderBottom(1).BorderColor(Colors.Grey.Darken2).PaddingBottom(10).Row(row =>
                {
                    row.RelativeItem().Column(col =>
                    {
                        col.Item().Text("KRÓLESTWO PODZIEMI — REJESTR HADESU").FontSize(16).Bold();
                        col.Item().Text("Oficjalny Akt Przecięcia Nici Życia i Sądu Duszy").FontSize(10).FontColor(Colors.Grey.Darken1);
                    });
                    row.ConstantItem(120).AlignRight().Text($"Sygnatura: #{nic.Id:D4}").FontSize(11).Bold();
                });

                page.Content().PaddingVertical(20).Column(col =>
                {
                    col.Spacing(14);

                    col.Item().Background(Colors.Grey.Lighten4).Padding(12).Column(box =>
                    {
                        box.Spacing(5);
                        box.Item().Text("1. DANE ŚMIERTELNIKA").Bold().FontSize(12);
                        box.Item().Text($"Imię / Nazwa duszy: {nic.Smiertelnik.Imie}");
                        box.Item().Text($"Poziom pobożności za życia: {nic.Smiertelnik.PoziomPoboznosci} pkt");
                        box.Item().Text($"Bilans modlitw: złożonych {liczbaModlitw} (wysłuchanych: {zaakceptowane}, ukaranych: {ukarane})");
                    });

                    col.Item().Background(Colors.Grey.Lighten4).Padding(12).Column(box =>
                    {
                        box.Spacing(5);
                        box.Item().Text("2. KRONIKA NICI ŻYCIA (MOJRY)").Bold().FontSize(12);
                        box.Item().Text($"Data rozpoczęcia przędzenia: {nic.DataUtworzenia:yyyy-MM-dd HH:mm} UTC");
                        box.Item().Text($"Data przecięcia nici: {(nic.DataPrzeciecia.HasValue ? $"{nic.DataPrzeciecia:yyyy-MM-dd HH:mm} UTC" : "-")}");
                        box.Item().Text($"Data osądzenia duszy: {(nic.DataOsadzenia.HasValue ? $"{nic.DataOsadzenia:yyyy-MM-dd HH:mm} UTC" : "-")}");
                    });

                    col.Item().Border(1).BorderColor(Colors.Black).Padding(14).Column(box =>
                    {
                        box.Spacing(8);
                        box.Item().Text("3. SENTENCJA WYROKU TRYBUNAŁU PODZIEMI").Bold().FontSize(12);
                        box.Item().Text($"Przeznaczenie: {przeznaczenieOpis}").Bold();
                        box.Item().Text("Uzasadnienie sędziego:").SemiBold();
                        box.Item().Text(nic.UzasadnienieWyroku ?? "Brak uzasadnienia.");
                    });

                    col.Item().PaddingTop(25).AlignRight().Column(sig =>
                    {
                        sig.Item().Text("Zatwierdzono pieczęcią Władcy Podziemi,").Italic();
                        sig.Item().Text("Hades — Pan Umarłych").Bold();
                    });
                });

                page.Footer().AlignCenter().Text(x =>
                {
                    x.Span("System OLYMPUS • Wygenerowano: ");
                    x.Span($"{DateTime.UtcNow:yyyy-MM-dd HH:mm} UTC • Strona ");
                    x.CurrentPageNumber();
                    x.Span(" z ");
                    x.TotalPages();
                });
            });
        });

        return dokument.GeneratePdf();
    }
}