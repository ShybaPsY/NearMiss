using NearMiss.Application;
using NearMiss.Infrastructure;
using NearMiss.Web.Setup;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("NearMiss")
    ?? throw new InvalidOperationException("The connection string 'NearMiss' is not configured.");

builder.Services.AddApplication();
builder.Services.AddInfrastructure(connectionString);
builder.Services.AddNearMissIdentity();
builder.Services.AddNearMissWeb(builder.Configuration);

var app = builder.Build();

// Fail at startup, not on the first page, when Site:TimeZone names a zone this machine does not know.
_ = app.Services.GetRequiredService<SiteTime>();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/error");
    app.UseHsts();
}

app.UseStatusCodePagesWithReExecute("/error/{0}");
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets().AllowAnonymous();
app.MapHealthChecks("/health").AllowAnonymous();
app.MapControllers().WithStaticAssets();

await app.PrepareDatabaseAsync();
await app.RunAsync();
