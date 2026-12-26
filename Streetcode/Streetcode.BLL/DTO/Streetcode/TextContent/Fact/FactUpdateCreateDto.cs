using Streetcode.BLL.Enums;

namespace Streetcode.BLL.DTO.Streetcode.TextContent.Fact
{
    public class FactUpdateCreateDto : FactDto
    {
        public ModelState ModelState { get; set; }
        public string? ImageDescription { get; set; }
    }
}