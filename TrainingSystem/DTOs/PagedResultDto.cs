namespace TrainingSystem.Models.DTOs
{
    public class PagedResultDto<T>
    {
        public List<T> Items { get; set; } = new();

        public int CurrentPage { get; set; }

        public int TotalPages { get; set; }

        public int TotalCount { get; set; }
    }
}