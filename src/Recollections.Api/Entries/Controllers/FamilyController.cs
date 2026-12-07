using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Neptuo.Recollections.Accounts;
using Neptuo.Recollections.Entries.Beings;
using Neptuo.Recollections.Entries.Families;
using Neptuo.Recollections.Sharing;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Neptuo.Recollections.Entries.Controllers
{
    [ApiController]
    [Route("api/families")]
    public class FamilyController : ControllerBase
    {
        private readonly DataContext db;
        private readonly IUserNameProvider userNames;
        private readonly ShareStatusService shareStatus;
        private readonly IConnectionProvider connections;
        private readonly FamilyAccessService familyAccess;
        private readonly BeingListMapper beingListMapper;

        public FamilyController(DataContext db, IUserNameProvider userNames, ShareStatusService shareStatus, IConnectionProvider connections, FamilyAccessService familyAccess, BeingListMapper beingListMapper)
            : base(db, shareStatus)
        {
            Ensure.NotNull(db, "db");
            Ensure.NotNull(userNames, "userNames");
            Ensure.NotNull(shareStatus, "shareStatus");
            Ensure.NotNull(connections, "connections");
            Ensure.NotNull(familyAccess, "familyAccess");
            Ensure.NotNull(beingListMapper, "beingListMapper");
            this.db = db;
            this.userNames = userNames;
            this.shareStatus = shareStatus;
            this.connections = connections;
            this.familyAccess = familyAccess;
            this.beingListMapper = beingListMapper;
        }

        [HttpGet]
        [ProducesDefaultResponseType(typeof(List<FamilyListModel>))]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<ActionResult<List<FamilyListModel>>> GetList()
        {
            string userId = HttpContext.User.FindUserId();
            if (userId == null)
                return Unauthorized();

            var connectedUsers = await connections.GetConnectedUsersForAsync(userId);

            List<Family> entities = await familyAccess.GetReadableFamilies(userId, connectedUsers)
                .OrderBy(f => f.Name)
                .ToListAsync();

            var familyIds = entities.Select(f => f.Id).ToList();
            var counts = await familyAccess.GetReadableBeings(userId, connectedUsers)
                .Where(b => b.FamilyId != null && familyIds.Contains(b.FamilyId))
                .GroupBy(b => b.FamilyId)
                .Select(g => new { FamilyId = g.Key, Count = g.Count() })
                .ToDictionaryAsync(g => g.FamilyId, g => g.Count);

            var models = entities
                .Select(f =>
                {
                    var model = new FamilyListModel();
                    MapEntityToModel(f, model);
                    model.Beings = counts.TryGetValue(f.Id, out int count) ? count : 0;
                    return model;
                })
                .ToList();

            for (int i = 0; i < models.Count; i++)
                models[i].IsEditable = await familyAccess.GetPermissionAsync(entities[i], userId) == Permission.CoOwner;

            var names = await userNames.GetUserNamesAsync(models.Select(m => m.UserId).ToArray());
            for (int i = 0; i < models.Count; i++)
                models[i].UserName = names[i];

            return Ok(models);
        }

        [HttpGet("{id}")]
        [ProducesDefaultResponseType(typeof(AuthorizedModel<FamilyModel>))]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public Task<IActionResult> Get(string id) => RunFamilyAsync(id, Permission.Read, async (entity, permission) =>
        {
            string userId = HttpContext.User.FindUserId() ?? ShareStatusService.PublicUserId;
            var connectedUsers = await connections.GetConnectedUsersForAsync(userId);

            List<Being> members = await familyAccess.GetReadableBeings(userId, connectedUsers)
                .Where(b => b.FamilyId == entity.Id)
                .OrderBy(b => b.Name)
                .ToListAsync();

            var model = new FamilyModel();
            MapEntityToModel(entity, model);
            model.Beings = await beingListMapper.MapAsync(members, userId, connectedUsers);

            return Ok(new AuthorizedModel<FamilyModel>(model)
            {
                OwnerId = entity.UserId,
                OwnerName = await userNames.GetUserNameAsync(entity.UserId),
                UserPermission = permission
            });
        });

        [HttpGet("{id}/candidates")]
        [ProducesDefaultResponseType(typeof(List<BeingListModel>))]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public Task<IActionResult> GetCandidates(string id) => RunFamilyAsync(id, Permission.CoOwner, async (entity, permission) =>
        {
            string userId = HttpContext.User.FindUserId();
            var connectedUsers = await connections.GetConnectedUsersForAsync(userId);

            List<Being> beings = (await familyAccess.GetEditableBeingsAsync(userId, connectedUsers))
                .Where(b => b.FamilyId != entity.Id)
                .ToList();

            return Ok(await beingListMapper.MapAsync(beings, userId, connectedUsers));
        });

        [HttpPost]
        [ProducesDefaultResponseType(typeof(FamilyModel))]
        [ProducesResponseType(StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<IActionResult> Create(FamilyModel model)
        {
            string userId = HttpContext.User.FindUserId();
            if (userId == null)
                return Unauthorized();

            var entity = new Family()
            {
                Id = String.IsNullOrEmpty(model.Id) ? Guid.NewGuid().ToString() : model.Id,
                UserId = userId,
                Created = DateTime.Now
            };
            MapModelToEntity(model, entity);

            await db.Families.AddAsync(entity);
            await db.SaveChangesAsync();

            MapEntityToModel(entity, model);
            return CreatedAtAction(nameof(Get), new { id = entity.Id }, model);
        }

        [HttpPut("{id}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public Task<IActionResult> Update(string id, FamilyModel model) => RunFamilyAsync(id, Permission.CoOwner, async (entity, permission) =>
        {
            MapModelToEntity(model, entity);

            db.Families.Update(entity);
            await db.SaveChangesAsync();

            return NoContent();
        });

        [HttpDelete("{id}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public Task<IActionResult> Delete(string id) => RunFamilyAsync(id, Permission.CoOwner, async (entity, permission) =>
        {
            if (entity.UserId != HttpContext.User.FindUserId())
                return Unauthorized();

            List<Being> members = await db.Beings.Where(b => b.FamilyId == entity.Id).ToListAsync();
            foreach (Being member in members)
                member.FamilyId = null;

            db.Families.Remove(entity);
            await db.SaveChangesAsync();

            return Ok();
        });

        [HttpPut("{id}/beings/{beingId}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public Task<IActionResult> AddBeing(string id, string beingId) => RunFamilyAsync(id, Permission.CoOwner, (family, familyPermission) =>
            RunBeingAsync(beingId, Permission.CoOwner, async being =>
            {
                being.FamilyId = family.Id;
                await db.SaveChangesAsync();
                return NoContent();
            })
        );

        [HttpDelete("{id}/beings/{beingId}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public Task<IActionResult> RemoveBeing(string id, string beingId) => RunFamilyAsync(id, Permission.Read, (family, familyPermission) =>
            RunBeingAsync(beingId, Permission.CoOwner, async being =>
            {
                if (being.FamilyId != family.Id)
                    return NotFound();

                being.FamilyId = null;
                await db.SaveChangesAsync();
                return NoContent();
            })
        );

        private async Task<IActionResult> RunFamilyAsync(string familyId, Permission sharePermission, Func<Family, Permission, Task<IActionResult>> handler)
        {
            Ensure.NotNullOrEmpty(familyId, "familyId");

            if (HttpContext.User.FindUserId() == null)
                return Unauthorized();

            Family entity = await db.Families.FindAsync(familyId);
            return await RunAsync(entity, sharePermission, familyAccess.GetPermissionAsync, handler);
        }

        private static void MapEntityToModel(Family entity, FamilyListModel model)
        {
            model.Id = entity.Id;
            model.UserId = entity.UserId;
            model.Name = entity.Name;
            model.Icon = entity.Icon;
        }

        private static void MapEntityToModel(Family entity, FamilyModel model)
        {
            model.Id = entity.Id;
            model.UserId = entity.UserId;
            model.Name = entity.Name;
            model.Icon = entity.Icon;
        }

        private static void MapModelToEntity(FamilyModel model, Family entity)
        {
            entity.Name = model.Name;
            entity.Icon = model.Icon;
        }
    }
}
