using Microsoft.EntityFrameworkCore;
using WebPush;
using Workbench.Api.Data;

namespace Workbench.Api.Notifications;

// Holds the server's VAPID identity. Phones subscribe against the public key, and every push is
// signed with the private key, so Google's push service knows the message really came from this app.
public class PushKeyring
{
    private VapidDetails? _details;

    public VapidDetails Details => _details ?? throw new InvalidOperationException("Push keys not loaded yet.");

    public string PublicKey => Details.PublicKey;

    public async Task LoadAsync(WorkbenchDbContext db, string subject)
    {
        var pair = await db.VapidKeyPairs.FirstOrDefaultAsync();
        if (pair is null)
        {
            var generated = VapidHelper.GenerateVapidKeys();
            pair = new VapidKeyPair { PublicKey = generated.PublicKey, PrivateKey = generated.PrivateKey };
            db.VapidKeyPairs.Add(pair);
            await db.SaveChangesAsync();
        }

        _details = new VapidDetails(subject, pair.PublicKey, pair.PrivateKey);
    }
}
