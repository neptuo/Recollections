using Microsoft.AspNetCore.Components;
using Neptuo.Recollections.Accounts.Components;
using Neptuo.Recollections.Entries.Families;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Neptuo.Recollections.Entries.Pages
{
    public partial class Families
    {
        [Inject]
        protected Navigator Navigator { get; set; }

        [Inject]
        protected Api Api { get; set; }

        protected bool IsLoading { get; set; }
        protected bool IsSaving { get; set; }

        public string Name { get; set; }
        public List<string> ErrorMessages { get; } = new List<string>();

        public List<FamilyListModel> Items { get; } = new List<FamilyListModel>();

        protected async override Task OnInitializedAsync()
        {
            IsLoading = true;

            await base.OnInitializedAsync();

            Items.Clear();
            Items.AddRange(await Api.GetFamilyListAsync());
            IsLoading = false;
        }

        protected async Task CreateAsync()
        {
            ErrorMessages.Clear();
            if (String.IsNullOrWhiteSpace(Name))
            {
                ErrorMessages.Add("Family name is required.");
                return;
            }

            IsSaving = true;
            try
            {
                var model = new FamilyModel()
                {
                    Id = Guid.NewGuid().ToString(),
                    Name = Name
                };

                await Api.CreateFamilyAsync(model);
                Navigator.OpenFamilyDetail(model.Id);
            }
            finally
            {
                IsSaving = false;
            }
        }
    }
}
