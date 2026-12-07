using System;
using System.ComponentModel.DataAnnotations;

namespace Neptuo.Recollections.Entries
{
    public class Family : IOwnerByUser
    {
        [Key]
        public string Id { get; set; }

        public string UserId { get; set; }

        public string Name { get; set; }
        public string Icon { get; set; }

        public DateTime Created { get; set; }
    }
}
