using System;
using System.Globalization;
using ExiledToolkit.Game;
using ExiledToolkit.Web;
using KitchenExpanded.Core;

namespace KitchenExpanded.Adapters;

/// <summary>
/// The fuel backup switch on the cooking screen. <see cref="StovePower"/> says what to show when the screen opens on one
/// of our stoves and when anything on it changes; page.js, run in the web UI's root document, draws it in the cooking
/// page and sends back each flip of the switch and each click on the first fuel slot. The web view can reload and lose
/// the script, so a probe asks every few seconds whether it is still there, and the page's answer that it is not sends
/// it again. Everything here runs on the main thread.
/// </summary>
internal static class StovePage
{
    private const string ScriptResource = "KitchenExpanded.page.js";
    private const string Handle = "window.__slkitchen";
    private const string NoScriptMessage = "slmod|kitchenexpanded|noscript";
    private const string BackupMessage = "slmod|kitchenexpanded|backup|";

    private static Action<string> _warn = _ => { };
    private static WebPage? _page;
    private static bool _hasReportedFailure;
    private static StoveScreen? _shown;
    private static bool _isShownChinese;
    private static bool _isSent;

    /// <param name="log">The install line and a failed run.</param>
    /// <param name="warn">A failure of this class, once.</param>
    public static void Start(Action<string> log, Action<string> warn)
    {
        _warn = warn;
        _page = new WebPage(typeof(StovePage).Assembly, ScriptResource, Handle, NoScriptMessage, log) { ToolkitScripts = new[] { WebPage.Look } };

        PageInbox.Listen(NoScriptMessage, _ => Install());
        PageInbox.Listen(BackupMessage, OnBackupFlipped);
    }

    /// <summary>Called every frame from the ticker; the Toolkit only probes every few seconds.</summary>
    public static void KeepInstalled(double now) => _page?.KeepInstalled(now);

    /// <summary>What the open screen shows, or null when no screen of ours is open. Sent only when it changed.</summary>
    public static void Show(StoveScreen? screen)
    {
        try
        {
            var isChinese = GameLanguage.IsChinese();

            if (_isSent && Equals(screen, _shown) && isChinese == _isShownChinese) return;

            _shown = screen;
            _isShownChinese = isChinese;
            _isSent = Send(screen?.Json(isChinese) ?? "null");
        }
        catch (Exception ex)
        {
            ReportOnce(ex);
        }
    }

    // A reloaded page has the script again but not the switch, so it is sent again as well.
    private static void Install()
    {
        try
        {
            if (_page?.Install() != true) return;

            _isSent = false;
            Show(_shown);
        }
        catch (Exception ex)
        {
            ReportOnce(ex);
        }
    }

    // "<id>|on" or "<id>|off".
    private static void OnBackupFlipped(string message)
    {
        try
        {
            var body = message.Substring(BackupMessage.Length);
            var bar = body.IndexOf('|');

            if (bar <= 0 || !long.TryParse(body.Substring(0, bar), NumberStyles.Integer, CultureInfo.InvariantCulture, out var id)) return;

            StovePower.SetBackup(id, body.Substring(bar + 1) == "on");
        }
        catch (Exception ex)
        {
            ReportOnce(ex);
        }
    }

    /// <summary>False when the page did not take it, so the next change tries again.</summary>
    private static bool Send(string json) => _page?.Run(Handle + "&&" + Handle + ".set(" + json + ")") == true;

    private static void ReportOnce(Exception ex)
    {
        if (_hasReportedFailure) return;

        _hasReportedFailure = true;
        _warn("the fuel backup switch on the cooking screen could not be updated (reported once): " + ex.Message);
    }
}
