namespace Library_Project.Helpers
{
    public class ImageHelper : IImageHelper
    {
        public async Task<string> UploadImageAsync(IFormFile imageFile, string folder)
        {
            string guid = Guid.NewGuid().ToString();
            String file = $"{guid}{Path.GetExtension(imageFile.FileName)}";

            string path = Path.Combine(
                Directory.GetCurrentDirectory(), 
                $"wwwroot\\images\\{folder}", 
                file);

            using(FileStream stream = new FileStream(path, FileMode.Create))
            {
                await imageFile.CopyToAsync(stream);
            }
            return $"~images/{folder}/{file}";
        }
    }
}
