using Microsoft.AspNetCore.Components;
using Neptuo.Recollections.Components;
using Neptuo.Recollections.Entries.Families;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Neptuo.Recollections.Entries.Components
{
    public partial class FamilyPicker
    {
        [Inject]
        protected Api Api { get; set; }

        [Inject]
        protected Navigator Navigator { get; set; }

        [Parameter]
        public EventCallback<FamilyListModel> Selected { get; set; }

        protected Modal Modal { get; set; }

        protected bool IsLoading { get; set; }
        protected List<FamilyListModel> Families { get; } = new List<FamilyListModel>();
        protected string SelectedFamilyId { get; set; }

        public async void Show(string familyId = null)
        {
            SelectedFamilyId = familyId;
            Modal.Show();

            IsLoading = true;
            Families.Clear();
            StateHasChanged();

            // Only families the user can edit can accept the being; keep the current one visible to show the selection.
            Families.AddRange((await Api.GetFamilyListAsync()).Where(f => f.IsEditable || f.Id == familyId));
            IsLoading = false;
            StateHasChanged();
        }

        protected async Task SelectAsync(FamilyListModel family)
        {
            if (family?.Id != SelectedFamilyId)
                await Selected.InvokeAsync(family);

            Modal.Hide();
        }
    }
}
