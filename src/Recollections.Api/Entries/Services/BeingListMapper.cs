using Microsoft.EntityFrameworkCore;
using Neptuo.Recollections.Accounts;
using Neptuo.Recollections.Entries.Beings;
using Neptuo.Recollections.Sharing;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Neptuo.Recollections.Entries;

public class BeingListMapper
{
    private readonly DataContext db;
    private readonly ShareStatusService shareStatus;
    private readonly IUserNameProvider userNames;

    public BeingListMapper(DataContext db, ShareStatusService shareStatus, IUserNameProvider userNames)
    {
        Ensure.NotNull(db, "db");
        Ensure.NotNull(shareStatus, "shareStatus");
        Ensure.NotNull(userNames, "userNames");
        this.db = db;
        this.shareStatus = shareStatus;
        this.userNames = userNames;
    }

    public static void MapEntityToModel(Being entity, BeingListModel model)
    {
        model.Id = entity.Id;
        model.UserId = entity.UserId;
        model.Name = entity.Name;
        model.Icon = entity.Icon;
        model.FamilyId = entity.FamilyId;
    }

    public async Task<List<BeingListModel>> MapAsync(IReadOnlyCollection<Being> entities, string userId, ConnectedUsersModel connectedUsers)
    {
        List<BeingListModel> models = new List<BeingListModel>();
        foreach (Being entity in entities)
        {
            var model = new BeingListModel();
            models.Add(model);

            MapEntityToModel(entity, model);

            model.Entries = await shareStatus.OwnedByOrExplicitlySharedWithUser(db, db.Entries, [userId, ShareStatusService.PublicUserId], connectedUsers)
                .Where(e => e.Beings.Contains(entity))
                .CountAsync();
        }

        var names = await userNames.GetUserNamesAsync(models.Select(e => e.UserId).ToArray());
        for (int i = 0; i < models.Count; i++)
            models[i].UserName = names[i];

        return models;
    }
}
