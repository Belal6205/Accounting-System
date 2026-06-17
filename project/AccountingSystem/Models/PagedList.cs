namespace AccountingSystem.Models;

public class PagedList<T>
{
    public List<T> Items { get; set; } = new();
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
    public int TotalCount { get; set; }
    public int TotalPages => (int)Math.Ceiling(TotalCount / (double)PageSize);
    public string? Search { get; set; }
    public bool HasPrev => Page > 1;
    public bool HasNext => Page < TotalPages;
}
