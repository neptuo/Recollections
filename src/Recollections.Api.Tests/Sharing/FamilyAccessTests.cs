using System.Net;
using System.Net.Http.Json;
using Neptuo.Recollections.Entries.Beings;
using Neptuo.Recollections.Entries.Families;
using Neptuo.Recollections.Sharing;
using Neptuo.Recollections.Tests.Infrastructure;
using Xunit;

namespace Neptuo.Recollections.Tests.Sharing;

public class FamilyAccessTests : IClassFixture<ApiFactory>, IAsyncLifetime
{
    private readonly ApiFactory factory;

    private const string OwnerUserId = "f-owner-id";
    private const string OwnerUserName = "fowner";
    private const string ReaderUserId = "f-reader-id";
    private const string ReaderUserName = "freader";
    private const string CoOwnerUserId = "f-coowner-id";
    private const string CoOwnerUserName = "fcoowner";
    private const string StrangerUserId = "f-stranger-id";
    private const string StrangerUserName = "fstranger";

    private const string InheritedBeingId = "f-being-inh";
    private const string PrivateBeingId = "f-being-private";
    private const string AddableBeingId = "f-being-addable";
    private const string DeletedFamilyBeingId = "f-being-deleted-family";
    private const string CoOwnerBeingId = "f-being-coowner";
    private const string SharedReadBeingId = "f-being-shared-read";

    private const string FamilyId = "f-family";
    private const string EmptyFamilyId = "f-family-empty";
    private const string DeletedFamilyId = "f-family-deleted";

    public FamilyAccessTests(ApiFactory factory)
    {
        this.factory = factory;
    }

    public async Task InitializeAsync()
    {
        await factory.SeedAsync(nameof(FamilyAccessTests), async (accountsDb, entriesDb) =>
        {
            await DatabaseSeeder.SeedUser(accountsDb, OwnerUserId, OwnerUserName);
            await DatabaseSeeder.SeedUser(accountsDb, ReaderUserId, ReaderUserName);
            await DatabaseSeeder.SeedUser(accountsDb, CoOwnerUserId, CoOwnerUserName);
            await DatabaseSeeder.SeedUser(accountsDb, StrangerUserId, StrangerUserName);

            await DatabaseSeeder.SeedConnection(accountsDb, OwnerUserId, ReaderUserId, Permission.Read, Permission.Read);
            await DatabaseSeeder.SeedConnection(accountsDb, OwnerUserId, CoOwnerUserId, Permission.CoOwner, Permission.Read);

            await DatabaseSeeder.SeedUserBeing(entriesDb, OwnerUserId, OwnerUserName);
            await DatabaseSeeder.SeedBeingShare(entriesDb, OwnerUserId, CoOwnerUserId, Permission.Read);
            await DatabaseSeeder.SeedBeing(entriesDb, InheritedBeingId, OwnerUserId, isSharingInherited: true);
            await DatabaseSeeder.SeedBeing(entriesDb, PrivateBeingId, OwnerUserId, isSharingInherited: false);
            await DatabaseSeeder.SeedBeing(entriesDb, AddableBeingId, OwnerUserId, isSharingInherited: true);
            await DatabaseSeeder.SeedBeing(entriesDb, DeletedFamilyBeingId, OwnerUserId, isSharingInherited: false);
            await DatabaseSeeder.SeedBeing(entriesDb, CoOwnerBeingId, CoOwnerUserId, isSharingInherited: false);
            await DatabaseSeeder.SeedBeing(entriesDb, SharedReadBeingId, OwnerUserId, isSharingInherited: false);
            await DatabaseSeeder.SeedBeingShare(entriesDb, SharedReadBeingId, CoOwnerUserId, Permission.Read);

            await DatabaseSeeder.SeedFamily(entriesDb, FamilyId, OwnerUserId, InheritedBeingId, PrivateBeingId, SharedReadBeingId);
            await DatabaseSeeder.SeedFamily(entriesDb, EmptyFamilyId, OwnerUserId);
            await DatabaseSeeder.SeedFamily(entriesDb, DeletedFamilyId, OwnerUserId, DeletedFamilyBeingId);
        });
    }

    public Task DisposeAsync() => Task.CompletedTask;

    private async Task<AuthorizedModel<FamilyModel>> GetFamilyAsync(HttpClient client, string familyId)
    {
        var response = await client.GetAsync($"/api/families/{familyId}");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await response.ReadJsonAsync<AuthorizedModel<FamilyModel>>();
    }

    [Fact]
    public async Task List_AsReader_ContainsFamilyWithAccessibleBeingOnly()
    {
        var client = factory.CreateClientForUser(ReaderUserId, ReaderUserName);
        var response = await client.GetAsync("/api/families");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var families = await response.ReadJsonAsync<List<FamilyListModel>>();
        var family = Assert.Single(families);
        Assert.Equal(FamilyId, family.Id);
        Assert.Equal(1, family.Beings);
        Assert.False(family.IsEditable);
    }

    [Fact]
    public async Task List_AsStranger_IsEmpty()
    {
        var client = factory.CreateClientForUser(StrangerUserId, StrangerUserName);
        var families = await (await client.GetAsync("/api/families")).ReadJsonAsync<List<FamilyListModel>>();
        Assert.Empty(families);
    }

    [Fact]
    public async Task List_AsOwner_ContainsEmptyFamily()
    {
        var client = factory.CreateClientForUser(OwnerUserId, OwnerUserName);
        var families = await (await client.GetAsync("/api/families")).ReadJsonAsync<List<FamilyListModel>>();
        Assert.Contains(families, f => f.Id == EmptyFamilyId);
    }

    [Fact]
    public async Task Detail_AsReader_ReturnsReadAndFiltersMembers()
    {
        var client = factory.CreateClientForUser(ReaderUserId, ReaderUserName);
        var result = await GetFamilyAsync(client, FamilyId);
        Assert.Equal(Permission.Read, result.UserPermission);
        var member = Assert.Single(result.Model.Beings);
        Assert.Equal(InheritedBeingId, member.Id);
    }

    [Fact]
    public async Task Detail_AsCoOwnerOfMember_ReturnsCoOwner()
    {
        var client = factory.CreateClientForUser(CoOwnerUserId, CoOwnerUserName);
        var result = await GetFamilyAsync(client, FamilyId);
        Assert.Equal(Permission.CoOwner, result.UserPermission);
    }

    [Fact]
    public async Task Detail_AsStranger_ReturnsUnauthorized()
    {
        var client = factory.CreateClientForUser(StrangerUserId, StrangerUserName);
        var response = await client.GetAsync($"/api/families/{FamilyId}");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Detail_EmptyFamilyAsReader_ReturnsUnauthorized()
    {
        var client = factory.CreateClientForUser(ReaderUserId, ReaderUserName);
        var response = await client.GetAsync($"/api/families/{EmptyFamilyId}");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Update_AsReader_ReturnsUnauthorized()
    {
        var client = factory.CreateClientForUser(ReaderUserId, ReaderUserName);
        var response = await client.PutAsJsonAsync($"/api/families/{FamilyId}", new FamilyModel { Id = FamilyId, Name = "Hacked" });
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Delete_AsCoOwnerOfMember_ReturnsUnauthorized()
    {
        var client = factory.CreateClientForUser(CoOwnerUserId, CoOwnerUserName);
        var response = await client.DeleteAsync($"/api/families/{FamilyId}");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Delete_AsOwner_ClearsMembers()
    {
        var client = factory.CreateClientForUser(OwnerUserId, OwnerUserName);
        var response = await client.DeleteAsync($"/api/families/{DeletedFamilyId}");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var being = await (await client.GetAsync($"/api/beings/{DeletedFamilyBeingId}")).ReadJsonAsync<AuthorizedModel<BeingModel>>();
        Assert.Null(being.Model.FamilyId);
    }

    [Fact]
    public async Task AddAndRemoveBeing_AsOwner_UpdatesBeingFamily()
    {
        var client = factory.CreateClientForUser(OwnerUserId, OwnerUserName);
        var response = await client.PutAsync($"/api/families/{EmptyFamilyId}/beings/{AddableBeingId}", null);
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        var being = await (await client.GetAsync($"/api/beings/{AddableBeingId}")).ReadJsonAsync<AuthorizedModel<BeingModel>>();
        Assert.Equal(EmptyFamilyId, being.Model.FamilyId);
        Assert.Equal($"Family {EmptyFamilyId}", being.Model.FamilyName);

        response = await client.DeleteAsync($"/api/families/{EmptyFamilyId}/beings/{AddableBeingId}");
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        being = await (await client.GetAsync($"/api/beings/{AddableBeingId}")).ReadJsonAsync<AuthorizedModel<BeingModel>>();
        Assert.Null(being.Model.FamilyId);
    }

    [Fact]
    public async Task AddBeing_AsReaderOfFamily_ReturnsUnauthorized()
    {
        var client = factory.CreateClientForUser(ReaderUserId, ReaderUserName);
        var response = await client.PutAsync($"/api/families/{FamilyId}/beings/{ReaderUserId}", null);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task AddBeing_WithoutCoOwnerOnBeing_ReturnsUnauthorized()
    {
        // CoOwner can edit the family, but only reads the owner's user being.
        var client = factory.CreateClientForUser(CoOwnerUserId, CoOwnerUserName);
        var response = await client.PutAsync($"/api/families/{FamilyId}/beings/{OwnerUserId}", null);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task RemoveBeing_WithoutCoOwnerOnBeing_ReturnsUnauthorized()
    {
        // CoOwner can edit the family, but only reads this member.
        var client = factory.CreateClientForUser(CoOwnerUserId, CoOwnerUserName);
        var response = await client.DeleteAsync($"/api/families/{FamilyId}/beings/{SharedReadBeingId}");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Candidates_AsCoOwnerOfMember_ContainsOnlyEditableBeingsOutsideFamily()
    {
        var client = factory.CreateClientForUser(CoOwnerUserId, CoOwnerUserName);
        var response = await client.GetAsync($"/api/families/{FamilyId}/candidates");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var candidates = await response.ReadJsonAsync<List<BeingListModel>>();
        Assert.DoesNotContain(candidates, b => b.Id == OwnerUserId);
        Assert.DoesNotContain(candidates, b => b.Id == InheritedBeingId);
        Assert.Contains(candidates, b => b.Id == AddableBeingId);
    }

    [Fact]
    public async Task AddBeing_AsCoOwnerOfMemberWithOwnBeing_Succeeds()
    {
        var client = factory.CreateClientForUser(CoOwnerUserId, CoOwnerUserName);
        var response = await client.PutAsync($"/api/families/{FamilyId}/beings/{CoOwnerBeingId}", null);
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }
}
