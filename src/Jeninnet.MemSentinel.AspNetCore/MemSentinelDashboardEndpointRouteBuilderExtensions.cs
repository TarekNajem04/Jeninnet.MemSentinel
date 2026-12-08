//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.AspNetCore;

/// <summary>
/// Endpoint mapping for the embedded MemSentinel diagnostics dashboard.
/// </summary>
public static class MemSentinelDashboardEndpointRouteBuilderExtensions {
    /// <summary>
    /// Maps the embedded MemSentinel diagnostics dashboard when <see cref="MemSentinelOptions.EnableDashboard"/> is enabled.
    /// </summary>
    /// <param name="endpoints">The endpoint route builder.</param>
    /// <returns>A route group builder when enabled; otherwise <see langword="null"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="endpoints"/> is <see langword="null"/>.</exception>
    /// <remarks>
    /// The dashboard is disabled by default. It serves local embedded HTML/JS with no external network calls and exposes
    /// memory posture and suspected leak targets; protect it with authentication/authorization in production.
    /// </remarks>
    public static RouteGroupBuilder? MapMemSentinelDashboard(this IEndpointRouteBuilder endpoints) {
        ArgumentNullException.ThrowIfNull(endpoints);

        var options = endpoints.ServiceProvider.GetRequiredService<IOptionsMonitor<MemSentinelOptions>>().CurrentValue;
        if(!options.EnableDashboard) {
            return null;
        }

        var store = endpoints.ServiceProvider.GetRequiredService<MemSentinelAlertStore>();
        var group = endpoints.MapGroup(options.DashboardPath);
        group.MapGet("/", () => Results.Content(DASHBOARD_HTML, "text/html; charset=utf-8"))
            .WithName("MemSentinelDashboard")
            .WithDisplayName("MemSentinel dashboard");
        group.MapGet("/data", () => Results.Ok(store.CreateReport()))
            .WithName("MemSentinelDashboardData")
            .WithDisplayName("MemSentinel dashboard data");

        return group;
    }

    private const string DASHBOARD_HTML =
        """
        <!doctype html>
        <html lang="en">
        <head>
        <meta charset="utf-8">
        <meta name="viewport" content="width=device-width,initial-scale=1">
        <title>MemSentinel Dashboard</title>
        <style>
        body{font-family:system-ui,-apple-system,Segoe UI,Roboto,sans-serif;margin:0;background:#0f172a;color:#e2e8f0}
        main{max-width:1100px;margin:0 auto;padding:20px}
        h1{margin:0 0 4px;font-size:24px} .muted{color:#94a3b8}
        .cards{display:grid;grid-template-columns:repeat(auto-fit,minmax(180px,1fr));gap:12px;margin:16px 0}
        .card{background:#111827;border:1px solid #334155;border-radius:10px;padding:12px}
        .label{font-size:12px;color:#94a3b8} .value{font-size:22px;font-weight:700;margin-top:4px}
        .panel{background:#111827;border:1px solid #334155;border-radius:10px;padding:12px;margin-top:16px}
        table{width:100%;border-collapse:collapse;font-size:13px}
        th,td{padding:8px;border-bottom:1px solid #243044;text-align:left;vertical-align:top}
        th{color:#94a3b8;font-weight:600}
        .pill{display:inline-block;padding:2px 8px;border-radius:999px;font-size:12px;background:#334155}
        .warn{background:#78350f;color:#fde68a}.crit{background:#7f1d1d;color:#fecaca}.info{background:#1e3a8a;color:#bfdbfe}
        svg{width:100%;height:180px;background:#0b1220;border-radius:8px}
        #status{margin-top:8px;font-size:12px;color:#94a3b8}
        </style>
        </head>
        <body>
        <main>
        <h1>Jeninnet.MemSentinel</h1>
        <div class="muted">Embedded diagnostics dashboard (local, no external calls)</div>
        <div id="status">Loading...</div>
        <div class="cards">
          <div class="card"><div class="label">Managed memory</div><div class="value" id="mem">-</div></div>
          <div class="card"><div class="label">Gen0 / Gen1 / Gen2</div><div class="value" id="gens">-</div></div>
          <div class="card"><div class="label">Active suspects</div><div class="value" id="suspects">-</div></div>
          <div class="card"><div class="label">Incidents</div><div class="value" id="incidents">-</div></div>
          <div class="card"><div class="label">Recent alerts</div><div class="value" id="alerts">-</div></div>
        </div>
        <div class="panel">
          <div class="label">Managed memory (live samples)</div>
          <svg id="chart" viewBox="0 0 600 180" preserveAspectRatio="none"></svg>
        </div>
        <div class="panel">
          <div class="label">Correlated incidents</div>
          <table>
            <thead><tr><th>Identity</th><th>Severity</th><th>First seen (UTC)</th><th>Last seen (UTC)</th><th>Count</th><th>Rate/min</th></tr></thead>
            <tbody id="incidentRows"><tr><td colspan="6" class="muted">No data yet.</td></tr></tbody>
          </table>
        </div>
        <div class="panel">
          <div class="label">Recent alerts</div>
          <table>
            <thead><tr><th>Time (UTC)</th><th>Severity</th><th>Category</th><th>Target</th><th>Description</th><th>Retention</th></tr></thead>
            <tbody id="rows"><tr><td colspan="6" class="muted">No data yet.</td></tr></tbody>
          </table>
        </div>
        </main>
        <script>
        const series=[]; const maxPoints=60;
        const memEl=document.getElementById('mem'); const gensEl=document.getElementById('gens');
        const suspectsEl=document.getElementById('suspects'); const alertsEl=document.getElementById('alerts');
        const incidentsEl=document.getElementById('incidents'); const incidentRowsEl=document.getElementById('incidentRows');
        const rowsEl=document.getElementById('rows'); const chart=document.getElementById('chart'); const statusEl=document.getElementById('status');
        function fmtBytes(n){const u=['B','KB','MB','GB']; let i=0,v=n; while(v>=1024&&i<u.length-1){v/=1024;i++;} return v.toFixed(i?1:0)+' '+u[i];}
        function esc(s){return String(s??'').replace(/[&<>"']/g,c=>({ '&':'&amp;','<':'&lt;','>':'&gt;','"':'&quot;',"'":'&#39;' }[c]));}
        function pill(sev){const s=String(sev||''); const cls=s==='Critical'?'crit':(s==='Warning'?'warn':'info'); return '<span class="pill '+cls+'">'+esc(s)+'</span>';}
        function draw(){chart.innerHTML=''; if(series.length===0)return; const w=600,h=180,p=10; const min=Math.min(...series), max=Math.max(...series), span=Math.max(1,max-min);
        let pts=''; for(let i=0;i<series.length;i++){const x=p+(i*(w-p*2)/Math.max(1,maxPoints-1)); const y=h-p-((series[i]-min)*(h-p*2)/span); pts+=(i?' ':'')+x.toFixed(1)+','+y.toFixed(1);} 
        chart.innerHTML='<polyline fill="none" stroke="#38bdf8" stroke-width="2" points="'+pts+'"/><text x="10" y="16" fill="#94a3b8" font-size="11">'+esc(fmtBytes(max))+'</text><text x="10" y="174" fill="#94a3b8" font-size="11">'+esc(fmtBytes(min))+'</text>';}
        async function refresh(){try{const base=location.pathname.endsWith('/')?location.pathname.slice(0,-1):location.pathname; const r=await fetch(base+'/data',{cache:'no-store'}); if(!r.ok) throw new Error('HTTP '+r.status); const d=await r.json();
        const m=d.memory||{}; const bytes=m.gcTotalMemoryBytes||0; memEl.textContent=fmtBytes(bytes); gensEl.textContent=(m.gen0Collections||0)+' / '+(m.gen1Collections||0)+' / '+(m.gen2Collections||0);
        const alerts=(d.recentAlerts||[]); const suspects=(d.activeSuspects||[]); alertsEl.textContent=alerts.length; suspectsEl.textContent=suspects.length;
        const incidents=(d.incidents||[]); incidentsEl.textContent=incidents.length;
        series.push(bytes); while(series.length>maxPoints) series.shift(); draw();
        incidentRowsEl.innerHTML=incidents.length?incidents.map(i=>'<tr><td>'+esc(i.identity)+'</td><td>'+pill(i.severity)+'</td><td>'+esc(i.firstSeen)+'</td><td>'+esc(i.lastSeen)+'</td><td>'+esc(i.alertCount)+'</td><td>'+esc((i.ratePerMinute||0).toFixed(2))+'</td></tr>').join(''):'<tr><td colspan="6" class="muted">No incidents.</td></tr>';
        rowsEl.innerHTML=alerts.length?alerts.slice().reverse().map(a=>'<tr><td>'+esc(a.timestamp)+'</td><td>'+pill(a.severity)+'</td><td>'+esc(a.category)+'</td><td>'+esc(a.targetName)+'</td><td>'+esc(a.description)+'</td><td>'+esc(a.retentionPath)+'</td></tr>').join(''):'<tr><td colspan="6" class="muted">No alerts.</td></tr>';
        statusEl.textContent='Updated '+new Date().toISOString()+' (schema '+esc(d.schemaVersion||'?')+')';
        }catch(e){statusEl.textContent='Refresh failed: '+e.message;}}
        refresh(); setInterval(refresh,2000);
        </script>
        </body>
        </html>
        """;
}
