using System.ComponentModel.DataAnnotations;
using Library_Project.Data.Enums;

namespace Library_Project.Data.Entities
{
    public enum TypeReader
    {
        Student, Teacher, General
    }
    public class Reader:IEntity
    {
        public int Id { get; set; }

        public string UserId { get; set; }
        public User User { get; set; }

        [Required]
        [MaxLength(200, ErrorMessage = "The field {0} can not exceed {1} characters length.")]
        public string Name { get; set; }

        [DataType(DataType.PhoneNumber)]
        [RegularExpression(@"^\+?[0-9]{9,15}$", ErrorMessage = "Invalid phone number.")]
        public string Contact { get; set; }

        [Display(Name = "Email Address")]
        [MaxLength(100, ErrorMessage = "The field {0} only can contain {1} characters.")]
        public string EmailAddress { get; set; }

        [Display(Name = "Reader Code")]
        [MaxLength(30)]
        public string ReaderCode { get; set; }

        public TypeReader Type { get; set; }

        public ReaderStatus Status { get; set; } = ReaderStatus.Registered;
    }

}
