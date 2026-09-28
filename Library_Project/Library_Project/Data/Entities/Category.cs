using System.ComponentModel.DataAnnotations;

namespace Library_Project.Data.Entities
{
    public class Category : IEntity
    {
        public int Id { get; set; }

        [Required]
        [MaxLength(200, ErrorMessage = "The field {0} can not exceed {1} characters length.")]
        public string Name { get; set; }

        public override string ToString()
        {
            return Name;
        }
    }
}
