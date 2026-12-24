namespace XlibraryPro.Domain.Models.MasterData;

public class StudentBatchModel
{
    public long   StudentBatchId  { get; set; }
    public string BatchName       { get; set; } = string.Empty;
    public int    SchoolYear      { get; set; }
    public long   ColourCodeId    { get; set; }
    public int    MaxBooksAllowed { get; set; }
}
