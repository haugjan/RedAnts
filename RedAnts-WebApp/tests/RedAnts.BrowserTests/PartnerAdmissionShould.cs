using System.Text.RegularExpressions;
using Microsoft.Playwright;

namespace RedAnts.BrowserTests;

[Collection(BrowserCollection.Name)]
public sealed class PartnerAdmissionShould(BrowserFixture browser)
{
    [E2EFact]
    public async Task AdmitAPartnerClubGuestAtAnEventThatAllowsThem()
    {
        var admin = await LoginAsync();
        var scanner = await HelperScannerAsync(admin);

        var eventCard = scanner.Locator(".event-card:not(.event-card--test):not(.event-card--rebook)").First;
        await Assertions.Expect(eventCard).ToBeVisibleAsync(new() { Timeout = 30_000 });
        var eventName = (await eventCard.Locator(".event-card__name").InnerTextAsync()).Trim();

        await SetPartnerCodesAsync(admin, eventName, true);
        try
        {
            await scanner.ReloadAsync();
            await OpenEventAsync(scanner, eventName);

            await scanner.Locator(".scan-action--extra").ClickAsync();
            var partnerRow = scanner.Locator(".scan-free-row", new() { HasTextRegex = new Regex("Partnerverein") });
            await Assertions.Expect(partnerRow).ToBeVisibleAsync(new() { Timeout = 15_000 });
            await browser.ShotAsync(scanner, "partner-extras");

            await partnerRow.Locator(".scan-free-btn--in").ClickAsync();
            var result = scanner.Locator(".scan-result--partner");
            await Assertions.Expect(result).ToBeVisibleAsync(new() { Timeout = 15_000 });
            await Assertions.Expect(result).ToContainTextAsync("Eingecheckt");
            await Assertions.Expect(result).ToContainTextAsync("Partnerverein");
            await browser.ShotAsync(scanner, "partner-checked-in");

            await result.ClickAsync();
            await scanner.Locator(".scan-action--extra").ClickAsync();
            await Assertions.Expect(partnerRow).ToContainTextAsync("1 drin", new() { Timeout = 15_000 });
            await partnerRow.Locator(".scan-free-btn--out").ClickAsync();
            await Assertions.Expect(scanner.Locator(".scan-result--partner")).ToContainTextAsync("Ausgecheckt", new() { Timeout = 15_000 });
        }
        finally
        {
            await SetPartnerCodesAsync(admin, eventName, false);
        }
    }

    [E2EFact]
    public async Task HideThePartnerButtonWhereForeignTicketsAreNotAllowed()
    {
        var admin = await LoginAsync();
        var scanner = await HelperScannerAsync(admin);

        var eventCard = scanner.Locator(".event-card:not(.event-card--test):not(.event-card--rebook)").First;
        await Assertions.Expect(eventCard).ToBeVisibleAsync(new() { Timeout = 30_000 });
        var eventName = (await eventCard.Locator(".event-card__name").InnerTextAsync()).Trim();

        await SetPartnerCodesAsync(admin, eventName, false);
        await scanner.ReloadAsync();
        await OpenEventAsync(scanner, eventName);

        await scanner.Locator(".scan-action--extra").ClickAsync();
        await Assertions.Expect(scanner.Locator(".scan-free-list")).ToBeVisibleAsync(new() { Timeout = 15_000 });
        await Assertions.Expect(scanner.Locator(".scan-free-row", new() { HasTextRegex = new Regex("Partnerverein") })).ToHaveCountAsync(0);
    }

    private static async Task OpenEventAsync(IPage scanner, string eventName)
    {
        await scanner.Locator(".event-card", new() { HasTextRegex = new Regex(Regex.Escape(eventName)) }).First.ClickAsync();
        var confirm = scanner.Locator(".scan-confirm__btn--yes");
        try
        {
            await confirm.WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 5_000 });
            await confirm.ClickAsync();
        }
        catch (PlaywrightException)
        {
        }
        await Assertions.Expect(scanner.Locator(".scan-view")).ToBeVisibleAsync(new() { Timeout = 30_000 });
    }

    private async Task SetPartnerCodesAsync(IPage admin, string eventName, bool allowed)
    {
        await admin.GotoAsync("/admin/ticketing?tab=events");
        await admin.WaitForLoadStateAsync(LoadState.NetworkIdle);
        var row = admin.Locator("tr", new() { HasTextRegex = new Regex(Regex.Escape(eventName)) }).First;
        await Assertions.Expect(row).ToBeVisibleAsync(new() { Timeout = 30_000 });
        await row.Locator("button.ta-icon-btn[title='Freieintritt-Kontingente bearbeiten']").ClickAsync();

        var dialog = admin.Locator(".ta-modal", new() { HasTextRegex = new Regex("Freieintritt-Kontingente") });
        await Assertions.Expect(dialog).ToBeVisibleAsync(new() { Timeout = 15_000 });
        await Assertions.Expect(dialog).ToContainTextAsync("Partnerverein");
        var toggle = dialog.Locator(".ta-conv-toggle input[type='checkbox']");
        await Assertions.Expect(toggle).ToBeVisibleAsync(new() { Timeout = 15_000 });
        if (await toggle.IsCheckedAsync() != allowed) await toggle.SetCheckedAsync(allowed);
        if (allowed) await browser.ShotAsync(admin, "partner-admin-switch");
        await dialog.GetByRole(AriaRole.Button, new() { NameRegex = new Regex("^Speichern$") }).ClickAsync();
        await Assertions.Expect(dialog).ToBeHiddenAsync(new() { Timeout = 30_000 });

        await admin.ReloadAsync();
        await admin.WaitForLoadStateAsync(LoadState.NetworkIdle);
        var reopened = admin.Locator("tr", new() { HasTextRegex = new Regex(Regex.Escape(eventName)) }).First;
        await reopened.Locator("button.ta-icon-btn[title='Freieintritt-Kontingente bearbeiten']").ClickAsync();
        await Assertions.Expect(dialog.Locator(".ta-conv-toggle input[type='checkbox']")).ToBeVisibleAsync(new() { Timeout = 15_000 });
        Assert.Equal(allowed, await dialog.Locator(".ta-conv-toggle input[type='checkbox']").IsCheckedAsync());
        await admin.Keyboard.PressAsync("Escape");
    }

    private async Task<IPage> HelperScannerAsync(IPage admin)
    {
        await admin.GotoAsync("/admin/ticketing?tab=helper");
        await admin.WaitForLoadStateAsync(LoadState.NetworkIdle);
        var activeCode = admin.Locator("tr:has(input[type='checkbox']:checked) code.ta-uuid").First;
        await Assertions.Expect(activeCode).ToBeVisibleAsync(new() { Timeout = 30_000 });
        var code = (await activeCode.InnerTextAsync()).Trim();

        var page = await browser.NewPageAsync();
        await page.GotoAsync("/scan/login");
        await page.Locator("input[name='password']").FillAsync(code);
        await page.GetByRole(AriaRole.Button, new() { NameRegex = new Regex("^Anmelden$") }).ClickAsync();
        await page.WaitForURLAsync(url => url.TrimEnd('/').EndsWith("/scan"), new() { Timeout = 30_000 });
        await Assertions.Expect(page.Locator(".scan-app__header")).ToContainTextAsync("Tickets scannen", new() { Timeout = 30_000 });
        return page;
    }

    private async Task<IPage> LoginAsync()
    {
        var page = await browser.NewPageAsync();
        await page.GotoAsync("/umbraco/login");
        await page.Locator("input[name='username'], input[type='email'], #email-input").First.FillAsync(browser.AgentUserName);
        await page.Locator("input[type='password']").First.FillAsync(browser.AgentPassword);
        await page.GetByRole(AriaRole.Button, new() { NameRegex = new Regex("^(Anmelden|Login|Log in)$", RegexOptions.IgnoreCase) }).ClickAsync();
        await page.WaitForURLAsync(url => !url.Contains("/login", StringComparison.OrdinalIgnoreCase), new() { Timeout = 30_000 });
        await Assertions.Expect(page.Locator("umb-backoffice, umb-app")).ToBeVisibleAsync(new() { Timeout = 30_000 });
        return page;
    }
}
