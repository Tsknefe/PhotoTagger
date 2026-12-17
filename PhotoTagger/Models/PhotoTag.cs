namespace PhotoTagger.Models
{
    public class PhotoTag
    {
        public int PhotoId { get; set; }
        public photo Photo { get; set; }
        public tag Tag { get; set; }
        public int TagId { get; set; }


    }
}
