using Microsoft.EntityFrameworkCore;
using Neptuo.Recollections.Accounts;
using Neptuo.Recollections.Sharing;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Neptuo.Recollections.Entries;

/// <summary>
/// Families don't have their own sharing.
/// A family is readable when the user owns it or can read at least one of its beings.
/// A family is editable by its owner or by a co-owner of any of its beings.
/// </summary>
public class FamilyAccessService
{
    private readonly DataContext db;
    private readonly ShareStatusService shareStatus;

    public FamilyAccessService(DataContext db, ShareStatusService shareStatus)
    {
        Ensure.NotNull(db, "db");
        Ensure.NotNull(shareStatus, "shareStatus");
        this.db = db;
        this.shareStatus = shareStatus;
    }

    public IQueryable<Being> GetReadableBeings(string userId, ConnectedUsersModel connectedUsers)
        => shareStatus.OwnedByOrExplicitlySharedWithUser(db, db.Beings, userId, connectedUsers);

    public IQueryable<Family> GetReadableFamilies(string userId, ConnectedUsersModel connectedUsers)
    {
        var beings = GetReadableBeings(userId, connectedUsers);
        return db.Families.Where(f => f.UserId == userId || beings.Any(b => b.FamilyId == f.Id));
    }

    public async Task<Permission?> GetPermissionAsync(Family family, string userId)
    {
        if (family.UserId == userId)
            return Permission.CoOwner;

        List<Being> members = await db.Beings
            .Where(b => b.FamilyId == family.Id)
            .ToListAsync();

        Permission? result = null;
        foreach (Being member in members)
        {
            Permission? permission = await shareStatus.GetBeingPermissionAsync(member, userId);
            if (permission == Permission.CoOwner)
                return Permission.CoOwner;

            if (permission == Permission.Read)
                result = Permission.Read;
        }

        return result;
    }

    public async Task<List<Being>> GetEditableBeingsAsync(string userId, ConnectedUsersModel connectedUsers)
    {
        List<Being> beings = await GetReadableBeings(userId, connectedUsers)
            .OrderBy(b => b.Name)
            .ToListAsync();

        List<Being> result = new List<Being>();
        foreach (Being being in beings)
        {
            if (await shareStatus.GetBeingPermissionAsync(being, userId) == Permission.CoOwner)
                result.Add(being);
        }

        return result;
    }
}
