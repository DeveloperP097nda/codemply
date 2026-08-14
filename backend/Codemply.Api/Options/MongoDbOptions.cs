using System.ComponentModel.DataAnnotations;

namespace Codemply.Api.Options;

public class MongoDbOptions
{
    public const string SectionName = "MongoDb";

    [Required]
    public string DatabaseName { get; set; } = string.Empty;
}
