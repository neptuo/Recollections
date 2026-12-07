namespace Neptuo.Recollections.Entries.Families
{
    public class FamilyListModel
    {
        public string UserId { get; set; }
        public string UserName { get; set; }

        public string Id { get; set; }
        public string Name { get; set; }
        public string Icon { get; set; }

        public int Beings { get; set; }
        public bool IsEditable { get; set; }
    }
}
