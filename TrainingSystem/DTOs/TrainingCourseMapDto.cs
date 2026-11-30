
namespace TrainingSystem.Models.DTOs
{
    public class TrainingCourseMapDto
    {
        // 管理者貼上的 Google Maps iframe 原始程式碼
        public string? MapEmbedCode { get; set; }

        // 是否移除原本的地圖
        public bool RemoveMap { get; set; }
    }
}
