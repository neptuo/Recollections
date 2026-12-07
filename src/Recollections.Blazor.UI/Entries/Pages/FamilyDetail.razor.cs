using Microsoft.AspNetCore.Components;
using Neptuo.Recollections.Accounts.Components;
using Neptuo.Recollections.Components;
using Neptuo.Recollections.Entries.Beings;
using Neptuo.Recollections.Entries.Components;
using Neptuo.Recollections.Entries.Families;
using Neptuo.Recollections.Sharing;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Neptuo.Recollections.Entries.Pages
{
    public partial class FamilyDetail
    {
        [Inject]
        protected Api Api { get; set; }

        [Inject]
        protected Navigator Navigator { get; set; }

        [Parameter]
        public string FamilyId { get; set; }

        private string loadedFamilyId;

        protected FamilyModel Model { get; set; }
        protected PermissionContainerState Permissions { get; } = new PermissionContainerState();
        protected BeingIconPicker IconPicker { get; set; }

        protected Modal CandidatesModal { get; set; }
        protected bool IsCandidatesLoading { get; set; }
        protected List<BeingListModel> Candidates { get; } = new List<BeingListModel>();

        protected async override Task OnParametersSetAsync()
        {
            await base.OnParametersSetAsync();

            if (loadedFamilyId != FamilyId)
            {
                loadedFamilyId = FamilyId;
                Model = null;
                await LoadAsync();
            }
        }

        protected async Task LoadAsync()
        {
            string requestedFamilyId = FamilyId;
            (FamilyModel model, _, Permission userPermission) = await Api.GetFamilyAsync(requestedFamilyId);

            if (requestedFamilyId != FamilyId)
                return;

            Model = model;

            Permissions.IsEditable = UserState.IsEditable && userPermission == Permission.CoOwner;
            Permissions.IsOwner = UserState.UserId == Model.UserId;
        }

        protected async Task SaveNameAsync(string value)
        {
            Model.Name = value;
            await Api.UpdateFamilyAsync(Model);
        }

        protected async Task SaveIconAsync(string value)
        {
            Model.Icon = value;
            await Api.UpdateFamilyAsync(Model);
            StateHasChanged();
        }

        protected async Task ShowCandidatesAsync()
        {
            CandidatesModal.Show();

            IsCandidatesLoading = true;
            Candidates.Clear();
            StateHasChanged();

            Candidates.AddRange(await Api.GetFamilyCandidatesAsync(Model.Id));
            IsCandidatesLoading = false;
            StateHasChanged();
        }

        protected async Task AddBeingAsync(BeingListModel being)
        {
            if (!await FamilyMoveConfirmation.ConfirmAsync(Navigator, being.Name, being.FamilyId, Model.Id, Model.Name))
                return;

            await Api.AddFamilyBeingAsync(Model.Id, being.Id);
            Candidates.Remove(being);
            await LoadAsync();
        }

        protected async Task DeleteAsync()
        {
            if (await Navigator.AskAsync($"Do you really want to delete family '{Model.Name}'? Beings won't be deleted."))
            {
                await Api.DeleteFamilyAsync(Model.Id);
                Navigator.OpenFamilies();
            }
        }
    }
}
