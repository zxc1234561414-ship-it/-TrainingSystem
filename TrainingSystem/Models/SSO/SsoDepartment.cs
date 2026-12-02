
using System.ComponentModel.DataAnnotations.Schema;

namespace TrainingSystem.Models.SSO;

[Table("departments", Schema = "dbo")]
public class SsoDepartment
{
    [Column("id")]
    public int Id { get; set; }

    [Column("name")]
    public string Name { get; set; } = string.Empty;

    [Column("parent_id")]
    public int? ParentId { get; set; }

    [Column("code")]
    public string? Code { get; set; }

    [Column("sort_order")]
    public int SortOrder { get; set; }
}
