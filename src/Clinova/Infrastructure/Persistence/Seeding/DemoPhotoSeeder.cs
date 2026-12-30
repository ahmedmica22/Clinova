using Clinova.Application.Common;
using Clinova.Application.Services;
using Clinova.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;

namespace Clinova.Infrastructure.Persistence.Seeding;

// Gives every doctor without a photo the picture named after them ("First Last.jpg" or .png) in a folder.
internal sealed class DemoPhotoSeeder(UserManager<ApplicationUser> users, ProfilePhotoService photos)
{
    public async Task RunAsync(string folder, CancellationToken ct)
    {
        foreach (var user in await users.GetUsersInRoleAsync(Roles.Doctor))
        {
            var name = Path.Combine(folder, $"{user.FirstName} {user.LastName}");
            var path = new[] { name + ".jpg", name + ".png" }.FirstOrDefault(File.Exists);
            if (user.ProfileImageUrl is not null || path is null) continue;

            var actor = DemoDataSeeder.Actor(user.Id, Roles.Doctor);
            await using var photo = File.OpenRead(path);
            await photos.UploadAsync(actor, photo, ct);
        }
    }
}
