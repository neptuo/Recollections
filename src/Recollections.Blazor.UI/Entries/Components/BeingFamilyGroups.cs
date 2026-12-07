using Neptuo.Recollections.Entries.Beings;
using Neptuo.Recollections.Entries.Families;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Neptuo.Recollections.Entries.Components
{
    public class BeingFamilyGroup
    {
        public string FamilyId { get; init; }
        public string Name { get; init; }
        public string Icon { get; init; }
        public List<BeingListModel> Beings { get; } = new List<BeingListModel>();
        public bool IsDefault { get; init; }
    }

    public static class BeingFamilyGroups
    {
        public const string OtherName = "Other";

        /// <summary>
        /// Groups beings by family. The family of the current user's being is first and marked as default,
        /// other families follow by name and beings without a (known) family are in a trailing "Other" group.
        /// </summary>
        public static List<BeingFamilyGroup> Create(IEnumerable<BeingListModel> beings, IEnumerable<FamilyListModel> families, string currentUserId)
        {
            Dictionary<string, FamilyListModel> familyById = families.ToDictionary(f => f.Id);
            string currentFamilyId = beings.FirstOrDefault(b => b.Id == currentUserId)?.FamilyId;

            var groups = new List<BeingFamilyGroup>();
            var other = new BeingFamilyGroup() { Name = OtherName, Icon = "users" };
            foreach (var familyBeings in beings.GroupBy(b => b.FamilyId != null && familyById.ContainsKey(b.FamilyId) ? b.FamilyId : null))
            {
                if (familyBeings.Key == null)
                {
                    other.Beings.AddRange(familyBeings);
                    continue;
                }

                FamilyListModel family = familyById[familyBeings.Key];
                var group = new BeingFamilyGroup()
                {
                    FamilyId = family.Id,
                    Name = family.Name,
                    Icon = family.Icon ?? "people-roof",
                    IsDefault = family.Id == currentFamilyId
                };
                group.Beings.AddRange(familyBeings);
                groups.Add(group);
            }

            groups.Sort((a, b) =>
            {
                if (a.IsDefault != b.IsDefault)
                    return a.IsDefault ? -1 : 1;

                return String.Compare(a.Name, b.Name, StringComparison.CurrentCultureIgnoreCase);
            });

            if (other.Beings.Count > 0)
                groups.Add(other);

            return groups;
        }
    }
}
