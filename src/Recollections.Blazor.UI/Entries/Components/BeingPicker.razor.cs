using Microsoft.AspNetCore.Components;
using Neptuo.Logging;
using Neptuo.Recollections.Accounts.Components;
using Neptuo.Recollections.Components;
using Neptuo.Recollections.Entries.Beings;
using Neptuo.Recollections.Entries.Families;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Neptuo.Recollections.Entries.Components
{
    public partial class BeingPicker
    {
        [Inject]
        protected Api Api { get; set; }

        [Inject]
        protected Navigator Navigator { get; set; }

        [Inject]
        protected ILog<BeingPicker> Log { get; set; }

        [Parameter]
        public EventCallback<List<string>> Selected { get; set; }

        [CascadingParameter]
        public UserState UserState { get; set; }

        protected Modal Modal { get; set; }

        private bool isFirstShow = true;

        protected bool IsLoading { get; set; }
        protected List<BeingFamilyGroup> Groups { get; } = new List<BeingFamilyGroup>();
        protected BeingFamilyGroup ActiveGroup { get; set; }
        protected static readonly List<BeingListModel> EmptyBeings = new List<BeingListModel>();
        protected List<string> SelectedIds { get; } = new List<string>();

        private async Task LoadAsync()
        {
            IsLoading = true;
            StateHasChanged();

            Task<List<BeingListModel>> beingsTask = Api.GetBeingListAsync();
            Task<List<FamilyListModel>> familiesTask = Api.GetFamilyListAsync();
            await Task.WhenAll(beingsTask, familiesTask);

            Groups.Clear();
            Groups.AddRange(BeingFamilyGroups.Create(beingsTask.Result, familiesTask.Result, UserState.UserId));
            ActiveGroup = Groups.FirstOrDefault();
            IsLoading = false;

            StateHasChanged();
        }

        private void OnItemClick(string id)
        {
            if (SelectedIds.Contains(id))
                SelectedIds.Remove(id);
            else
                SelectedIds.Add(id);

            Log.Info($"Selected beings: '{String.Join(", ", SelectedIds)}'.");
        }

        private string FormatGroupCount(BeingFamilyGroup group)
        {
            int selected = group.Beings.Count(b => SelectedIds.Contains(b.Id));
            return selected > 0 ? $"{selected}/{group.Beings.Count}" : group.Beings.Count.ToString();
        }

        private void OnSubmit()
        {
            Hide();
            _ = Selected.InvokeAsync(SelectedIds);
        }

        public void Show(IEnumerable<string> beingIds)
        {
            Ensure.NotNull(beingIds, "beingIds");

            SelectedIds.Clear();
            SelectedIds.AddRange(beingIds);

            Modal.Show();

            if (isFirstShow)
            {
                isFirstShow = false;
                _ = LoadAsync();
            }
        }

        public void Hide() => Modal.Hide();
    }
}
