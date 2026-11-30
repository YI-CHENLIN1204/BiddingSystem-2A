using 崴正.Data;
using System.Data;
using 崴正.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Http.Features;

System.Text.Encoding.RegisterProvider(
    System.Text.CodePagesEncodingProvider.Instance
);

var builder = WebApplication.CreateBuilder(args);

// Opt-in standalone package: loopback only until authentication and TLS are accepted.
var standalone = builder.Configuration.GetValue<bool>("Standalone:Enabled");
var publicDemo = builder.Configuration.GetValue<bool>("Standalone:PublicDemo");
if (publicDemo && !standalone)
    throw new InvalidOperationException("Public demo requires standalone mode.");
var interactiveDemo = builder.Configuration.GetValue<bool>("Standalone:InteractiveDemo");
if (interactiveDemo && (!standalone || publicDemo))
    throw new InvalidOperationException("Interactive demo requires standalone mode without public demo.");
// Public interactive access is a separate, explicit opt-in; default stays loopback.
var publicInteractive = builder.Configuration.GetValue<bool>("Standalone:PublicInteractive");
var publicHost = builder.Configuration["Standalone:PublicHost"];
if (publicInteractive && (!interactiveDemo || !builder.Configuration.GetValue<bool>("Standalone:AcceptAnonymousWrites") ||
    string.IsNullOrWhiteSpace(publicHost) || Uri.CheckHostName(publicHost) == UriHostNameType.Unknown))
    throw new InvalidOperationException("Public interactive requires interactive demo, explicit anonymous-write acknowledgement and a valid public host.");
if (publicInteractive && !string.IsNullOrWhiteSpace(builder.Configuration["OneD:BaseUrl"]))
    throw new InvalidOperationException("Public interactive cannot use external 1D integration.");
var apiOnly = builder.Configuration.GetValue<bool>("Standalone:ApiOnly");
if (apiOnly && (!standalone || publicDemo || interactiveDemo || publicInteractive))
    throw new InvalidOperationException("API-only mode requires authenticated loopback standalone mode.");
var standaloneAccess = standalone && !publicDemo && !interactiveDemo ? new StandaloneAccess(builder.Configuration) : null;
var standalonePort = builder.Configuration.GetValue<int?>("Standalone:Port") ?? 9973;
if (standalone && (standalonePort < 1024 || standalonePort > 65535))
    throw new InvalidOperationException("Invalid standalone port.");
var spaRoot = Path.Combine(builder.Environment.ContentRootPath, "wwwroot");
if (standalone && !apiOnly && !File.Exists(Path.Combine(spaRoot, "index.html")))
    throw new InvalidOperationException("Standalone frontend build is missing.");

builder.WebHost.ConfigureKestrel(options =>
{
    if (publicDemo || publicInteractive)
        options.Listen(System.Net.IPAddress.Any, standalonePort);
    else if (standalone)
        options.ListenLocalhost(standalonePort);
    options.Limits.MaxRequestBodySize =
        100 * 1024 * 1024;
});

builder.Services.AddControllers();
builder.Services.AddHttpContextAccessor();
builder.Services.AddCors(options =>
{
    options.AddPolicy("Frontend", policy =>
    {
        var allowedOrigins =
            builder.Configuration
                .GetSection("Cors:AllowedOrigins")
                .Get<string[]>()
            ?? new[] { "http://localhost:5173" };

        policy
            .WithOrigins(allowedOrigins)
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});
builder.Services.Configure<FormOptions>(options =>{options.MultipartBodyLengthLimit =100 * 1024 * 1024;});
builder.Services.AddScoped<ProjectSimilarityService>();
builder.Services.AddScoped<FinalBidService>();
builder.Services.AddScoped<MaterialMappingService>();
builder.Services.AddScoped<FinalBidImportService>();
builder.Services.AddScoped<FinalBidQueryService>();
builder.Services.AddScoped<UnitConversionService>();
builder.Services.AddScoped<EstimationSettingsService>();
builder.Services.AddScoped<ProjectManagementService>();
builder.Services.AddScoped<MaterialCategoryService>();
builder.Services.AddScoped<StandardMaterialService>();
builder.Services.AddScoped<AuditLogService>();
builder.Services.AddScoped<UnitCategoryService>();
builder.Services.AddScoped<UnitMasterService>();
builder.Services.AddScoped<TwoAPreprocessService>();
builder.Services.AddScoped<DetectionCategoryService>();
builder.Services.AddScoped<DetectionCategoryRangeService>();
builder.Services.AddScoped<TwoAQuantityAnalysisService>();
builder.Services.AddScoped<MajorCategoryPriceRangeService>();
builder.Services.AddScoped<AnalysisCaseService>();
builder.Services.AddScoped<MaterialCapabilityService>();
builder.Services.AddScoped<BulkMaterialEstimateService>();

builder.Services.AddHttpClient<OneDIntegrationService>(
    (serviceProvider, client) =>
    {
        var configuration =
            serviceProvider
                .GetRequiredService<IConfiguration>();

        var baseUrl =
            configuration["OneD:BaseUrl"];

        if (Uri.TryCreate(
                baseUrl,
                UriKind.Absolute,
                out var baseUri))
        {
            client.BaseAddress =
                baseUri;
        }

        client.Timeout =
            TimeSpan.FromSeconds(20);
    }
);


var connectionString =
    builder.Configuration.GetConnectionString("DefaultConnection");

if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException(
        "請使用 ConnectionStrings__DefaultConnection 環境變數設定資料庫連線字串。"
    );
}

// 暫時性診斷設定：避免重用 Supabase Pooler 已關閉的連線。
// 驗證連線穩定後，再依實測恢復連線池與調校效能。
// A publicly reachable anonymous instance must never use the production database.
if (publicDemo)
{
    var demo = new Npgsql.NpgsqlConnectionStringBuilder(connectionString);
    if (demo.Host != "127.0.0.1" || demo.Database != "2a_demo" || demo.Username != "2a_demo_reader")
        throw new InvalidOperationException("Public demo requires the isolated local 2a_demo database and reader account.");
    if (!string.IsNullOrWhiteSpace(builder.Configuration["OneD:BaseUrl"]))
        throw new InvalidOperationException("Public demo cannot use external 1D integration.");
}

var diagnosticConnectionString = new Npgsql.NpgsqlConnectionStringBuilder(connectionString)
{
    Pooling = false
}.ConnectionString;

// 暫時保留停用用戶端 pooling 的連線診斷設定。
// 不啟用全域 EnableRetryOnFailure：既有匯入、審核和發布流程使用明確交易，
 // 必須先逐一改為 execution strategy 包裹整筆交易，才能安全重試。
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseNpgsql(diagnosticConnectionString));

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();


builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders =
        ForwardedHeaders.XForwardedFor |
        ForwardedHeaders.XForwardedProto |
        ForwardedHeaders.XForwardedHost;

    options.KnownIPNetworks.Clear();
    options.KnownProxies.Clear();
});

var app = builder.Build();
if (!standalone)
    app.UseForwardedHeaders();
else if (!publicDemo && !publicInteractive)
{
    // Do not accept untrusted forwarded headers or non-loopback clients.
    app.Use(async (context, next) =>
    {
        var address = context.Connection.RemoteIpAddress;
        if (address == null || !System.Net.IPAddress.IsLoopback(address.IsIPv4MappedToIPv6 ? address.MapToIPv4() : address))
        {
            context.Response.StatusCode = 403;
            return;
        }
        await next();
    });
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler(errorApp =>
    {
        errorApp.Run(async context =>
        {
            context.Response.StatusCode =
                StatusCodes.Status500InternalServerError;

            await context.Response.WriteAsJsonAsync(new
            {
                message = "伺服器處理請求時發生錯誤。",
                traceId = context.TraceIdentifier
            });
        });
    });

    app.UseHsts();
}

//app.UseHttpsRedirection();

if (standalone)
{
    if (publicDemo)
    {
        app.Use(async (context, next) =>
        {
            context.Response.Headers.CacheControl = "no-store";
            if (!HttpMethods.IsGet(context.Request.Method) && !HttpMethods.IsHead(context.Request.Method))
            {
                context.Response.StatusCode = 403;
                await context.Response.WriteAsJsonAsync(new { message = "公開展示模式僅供瀏覽，不開放修改或上傳。" });
                return;
            }
            // No cross-origin browser access or integration proxy in the anonymous mode.
            if (context.Request.Headers.ContainsKey("Origin") &&
                !string.Equals(context.Request.Headers.Origin.ToString(),
                    context.Request.Scheme + "://" + context.Request.Host.Value, StringComparison.OrdinalIgnoreCase))
            {
                context.Response.StatusCode = 403;
                return;
            }
            if (context.Request.Path.StartsWithSegments("/api/oned", StringComparison.OrdinalIgnoreCase)
                || context.Request.Path.StartsWithSegments("/api/onedintegration", StringComparison.OrdinalIgnoreCase)
                || context.Request.Path.StartsWithSegments("/api/one-d", StringComparison.OrdinalIgnoreCase))
            {
                context.Response.StatusCode = 403;
                return;
            }
            await next();
        });
    }
    else if (interactiveDemo)
    {
        app.Use(async (context, next) =>
        {
            context.Response.Headers.CacheControl = "no-store";
            var request = context.Request;
            var host = request.Host.Host;
            if (!string.Equals(host, "localhost", StringComparison.OrdinalIgnoreCase)
                && host != "127.0.0.1" && host != "[::1]" && host != "::1"
                && !(publicInteractive && string.Equals(host, publicHost, StringComparison.OrdinalIgnoreCase)))
            {
                context.Response.StatusCode = 403;
                return;
            }
            if (publicInteractive && !(HttpMethods.IsGet(request.Method) && string.Equals(request.Path.Value, "/api/one-d/status", StringComparison.OrdinalIgnoreCase))
                && (request.Path.StartsWithSegments("/api/oned", StringComparison.OrdinalIgnoreCase)
                || request.Path.StartsWithSegments("/api/onedintegration", StringComparison.OrdinalIgnoreCase)
                || request.Path.StartsWithSegments("/api/one-d", StringComparison.OrdinalIgnoreCase)))
            {
                context.Response.StatusCode = 403;
                return;
            }
            var origin = request.Headers.Origin.ToString();
            if (request.Headers["Sec-Fetch-Site"].ToString() == "cross-site"
                || (origin.Length > 0 && !string.Equals(origin, request.Scheme + "://" + request.Host.Value, StringComparison.OrdinalIgnoreCase)))
            {
                context.Response.StatusCode = 403;
                return;
            }
            // Require the existing frontend request marker for mutations; not user authentication.
            if (!HttpMethods.IsGet(request.Method) && !HttpMethods.IsHead(request.Method)
                && request.Headers["X-2A-Request"].ToString() != "1")
            {
                context.Response.StatusCode = 403;
                return;
            }
            await next();
        });
    }
    else
        app.Use((context, next) => standaloneAccess!.Invoke(context, next));
    if (!apiOnly)
    {
        var files = new Microsoft.Extensions.FileProviders.PhysicalFileProvider(spaRoot);
        app.UseWhen(context => !context.Request.Path.StartsWithSegments("/api", StringComparison.OrdinalIgnoreCase)
            && !context.Request.Path.StartsWithSegments("/swagger", StringComparison.OrdinalIgnoreCase)
            && !context.Request.Path.StartsWithSegments("/health", StringComparison.OrdinalIgnoreCase),
            branch => branch.UseStaticFiles(new StaticFileOptions { FileProvider = files }));
    }
}

app.UseRouting();
if (!standalone) app.UseCors("Frontend");


// 資料庫連線由 EF Core / Npgsql 依照查詢與交易生命週期管理。
// 不在每個 HTTP request 手動保持長連線，避免 pooler 中斷造成後續查詢失敗。

app.MapControllers();

if (standalone)
    app.MapGet("/health/live", () => Results.Ok(new { status = "live" }));

if (standalone && !apiOnly)
{
    app.MapFallback(async context =>
    {
        var path = context.Request.Path;
        if ((!HttpMethods.IsGet(context.Request.Method) && !HttpMethods.IsHead(context.Request.Method))
            || path.StartsWithSegments("/api", StringComparison.OrdinalIgnoreCase)
            || path.StartsWithSegments("/swagger", StringComparison.OrdinalIgnoreCase)
            || path.StartsWithSegments("/health", StringComparison.OrdinalIgnoreCase)
            || path.StartsWithSegments("/assets", StringComparison.OrdinalIgnoreCase))
        {
            context.Response.StatusCode = 404;
            return;
        }
        context.Response.ContentType = "text/html; charset=utf-8";
        context.Response.Headers.CacheControl = "no-store";
        if (!HttpMethods.IsHead(context.Request.Method))
            await context.Response.SendFileAsync(Path.Combine(spaRoot, "index.html"));
    });
}

if (!standalone)
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.Run();
