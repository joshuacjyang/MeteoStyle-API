namespace prjMeteoStyle.DTOs.Favorites
{
    public class FavoriteDto
    {
        public long ProductId { get; set; }
        public DateTime CreatedAt { get; set; }

        public bool IsAvailable { get; set; }
    }
}
