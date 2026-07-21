using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace MedAvail.DataAccess.Ef6.Entities
{
    /// <summary>
    /// EF Core entity for package_id_map. The table has no primary key; configured
    /// as keyless (HasNoKey in PackageManagementEf6Context). All writes are done
    /// via parameterized raw SQL.
    /// </summary>
    [Keyless]
    [Table("package_id_map")]
    public class PackageIdMapEf6
    {
        [Column("package_id")]
        public int PackageId { get; set; }

        [Column("package_guid")]
        public string? PackageGuid { get; set; }
    }
}
