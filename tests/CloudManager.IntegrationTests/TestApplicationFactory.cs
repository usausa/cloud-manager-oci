namespace CloudManager;

using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

public sealed class TestApplicationFactory : WebApplicationFactory<Program>
{
    private readonly DirectoryInfo keyDirectory = Directory.CreateTempSubdirectory();

    private readonly string databaseFile = $"test-{Guid.NewGuid():N}.db";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("http_ports", string.Empty);
        builder.ConfigureTestServices(services => services.AddDataProtection().PersistKeysToFileSystem(keyDirectory).UseEphemeralDataProtectionProvider());
        builder.UseSetting("ConnectionStrings:Default", $"Data Source={databaseFile};Cache=Shared;Pooling=False");
        builder.UseSetting("Oci:DefaultProfile", "cloudmanager-test-" + Guid.NewGuid().ToString("N"));
        builder.UseSetting("Profiler:SqlLog:Enable", "false");
        builder.UseSetting("Log:HttpLog", "false");
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);

        if (disposing && Directory.Exists(keyDirectory.FullName))
        {
            keyDirectory.Delete(true);
        }

        if (disposing && File.Exists(databaseFile))
        {
            try
            {
                File.Delete(databaseFile);
            }
            catch (IOException)
            {
                // Ignore
            }
        }
    }
}
