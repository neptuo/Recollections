using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Neptuo.Recollections.Entries.Beings
{
    public class BeingModel
    {
        public string UserId { get; set; }

        public string Id { get; set; }
        public string Name { get; set; }
        public string Icon { get; set; }
        public string Text { get; set; }
        public string FamilyId { get; set; }
        public string FamilyName { get; set; }
        public DateTime? BirthDate { get; set; }
        public int? NameDayMonth { get; set; }
        public int? NameDayDay { get; set; }
    }
}
