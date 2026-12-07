using Neptuo.Recollections.Entries.Beings;
using System.Collections.Generic;

namespace Neptuo.Recollections.Entries.Families
{
    public class FamilyModel
    {
        public string UserId { get; set; }

        public string Id { get; set; }
        public string Name { get; set; }
        public string Icon { get; set; }

        public List<BeingListModel> Beings { get; set; } = new List<BeingListModel>();
    }
}
