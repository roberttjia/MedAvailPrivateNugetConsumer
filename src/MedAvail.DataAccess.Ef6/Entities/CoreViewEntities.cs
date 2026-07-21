using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace MedAvail.DataAccess.Ef6.Entities
{
    // EF Core entities for the two MedAvailDB views. Configured as keyless
    // (HasNoKey in context) since views have no primary key.

    [Keyless]
    [Table("allduplicateparts")]
    public class AllDuplicatePartsEf6
    {
        [Column("part_id")] public int PartId { get; set; }
        [Column("part_type_id")] public int PartTypeId { get; set; }
        [Column("node_id")] public int NodeId { get; set; }
    }

    [Keyless]
    [Table("bin_stats")]
    public class BinStatsEf6
    {
        [Column("bin_definition_id")] public int BinDefinitionId { get; set; }
        [Column("slot_count")] public int SlotCount { get; set; }
    }
}
