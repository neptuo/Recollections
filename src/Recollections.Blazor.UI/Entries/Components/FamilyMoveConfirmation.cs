using System.Threading.Tasks;

namespace Neptuo.Recollections.Entries.Components
{
    public static class FamilyMoveConfirmation
    {
        public static async Task<bool> ConfirmAsync(Navigator navigator, string beingName, string currentFamilyId, string targetFamilyId, string targetFamilyName)
        {
            if (currentFamilyId == null || targetFamilyId == null || currentFamilyId == targetFamilyId)
                return true;

            return await navigator.AskAsync($"'{beingName}' is already in another family. Do you want to move it to '{targetFamilyName}'?");
        }
    }
}
