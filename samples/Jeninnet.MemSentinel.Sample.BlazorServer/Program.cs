//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Sample.BlazorServer;

/// <summary>
/// Blazor Server entry point hosting the leaking vs fixed component patterns.
/// </summary>
internal static class Program {
    public static void Main(string[] args) {
        var builder = WebApplication.CreateBuilder(args);

        builder.Services.AddRazorComponents().AddInteractiveServerComponents();
        builder.Services.AddSingleton<NotificationHub>();
        builder.Services.AddMemSentinel();
        builder.Services.AddMemSentinelBlazor();
        builder.Services.AddSingleton<IAlertSink, ConsoleAlertSink>();

        var app = builder.Build();

        app.UseAntiforgery();
        app.UseMemSentinel();
        app.MapStaticAssets();
        app.MapRazorComponents<App>().AddInteractiveServerRenderMode();

        app.Run();
    }

    private sealed class ConsoleAlertSink : IAlertSink {
        public void Publish(MemoryAlert alert) {
            Console.WriteLine($"[ALERT] {alert.Severity} {alert.Category} target={alert.TargetName}");
            Console.WriteLine($"        {alert.Description}");
        }
    }
}
