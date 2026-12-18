// Program.cs
using Aspose.Cells;
using Aspose.Cells.GridJs;
using GridJsDemo.Models;
var builder = WebApplication.CreateBuilder(args);
var gridJsCacheDirectory = Path.Combine(builder.Environment.ContentRootPath, "App_Data", "GridJsCache");
var httpsRedirectionEnabled = builder.Configuration.GetValue("HttpsRedirection:Enabled", true);
Directory.CreateDirectory(gridJsCacheDirectory);
// Add MVC services
builder.Services.AddControllersWithViews();
builder.Services.AddHealthChecks();
// GridJs writes the workbook JSON straight to the response stream synchronously,
// which Kestrel and the IIS in-process handler refuse by default.
builder.WebHost.ConfigureKestrel(kestrel => kestrel.AllowSynchronousIO = true);
builder.Services.Configure<IISServerOptions>(iis => iis.AllowSynchronousIO = true);
// ---------------------------------------------------------------------
// GridJs service registration
// ---------------------------------------------------------------------
builder.Services.AddScoped<IGridJsService, GridJsService>();
builder.Services.Configure<GridJsOptions>(options =>
{
    // Keep the demo portable across Windows, macOS, and Linux.
    options.FileCacheDirectory = gridJsCacheDirectory;
    // • Base route name for all GridJs actions (e.g. /GridJs/LoadSpreadsheet)
    options.BaseRouteName = "/GridJs";
    // -----------------------------------------------------------------
    // SSRM switch. BlockRowSize is the rows served per block and also the
    // activation threshold: below SsrmOptions.MinBlockRowSize (200) the
    // value is ignored and every sheet keeps the regular whole sheet path.
    // -----------------------------------------------------------------
    options.Ssrm.BlockRowSize = 200;
});
var app = builder.Build();
// SSRM keeps one builder worker per open workbook alive for a while; stopping it on
// shutdown releases those workers and their temporary block files right away.
app.Lifetime.ApplicationStopping.Register(() => SsrmEngine.GetOrCreate().Shutdown());
// ---------------------------------------------------------------------
// GridJs runs on the Aspose.Cells API, so it needs the Aspose.Cells license.
// Without it every workbook the demo opens carries an extra Evaluation Warning sheet.
// The license is never committed: point ASPOSE_LICENSE_PATH at a copy that stays outside
// the repository, drop any *.lic file next to the project, or mount one at /app/license in
// a container. Aspose license file names are arbitrary, only the .lic extension is fixed,
// so the project lookup takes every *.lic it finds, the alphabetically first one winning.
// ---------------------------------------------------------------------
string licenseOverride = Environment.GetEnvironmentVariable("ASPOSE_LICENSE_PATH") ?? string.Empty;
string[] localLicenses = Directory.GetFiles(builder.Environment.ContentRootPath, "*.lic");
Array.Sort(localLicenses, StringComparer.OrdinalIgnoreCase);
string[] licenseCandidates = new string[2 + localLicenses.Length];
licenseCandidates[0] = licenseOverride;
licenseCandidates[1] = "/app/license";
localLicenses.CopyTo(licenseCandidates, 2);
License cellsLicense = new License();
foreach (string candidate in licenseCandidates)
{
    if (!string.IsNullOrWhiteSpace(candidate) && File.Exists(candidate))
    {
        cellsLicense.SetLicense(candidate);
        Console.WriteLine("Aspose.Cells license set from " + candidate);
        break;
    }
}
// ---------------------------------------------------------------------
// Middleware pipeline
// ---------------------------------------------------------------------
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    if (httpsRedirectionEnabled)
    {
        app.UseHsts();
        app.UseHttpsRedirection();
    }
}
app.UseDefaultFiles();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthorization();
// Map default MVC route
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");
app.MapHealthChecks("/health");
app.Run();
