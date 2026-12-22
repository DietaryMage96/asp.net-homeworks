using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;

namespace Domain.Models
{
    public class User : IdentityUser
    {
        //public int Id { get; set; }
        //public string Login {  get; set; }
        //public string Pass {  get; set; }
        //public string Name {  get; set; }
        //public string Surname {  get; set; }
        //public int Age {  get; set; }

        [Required]
        [MaxLength(30)]
        public string DisplayName { get; set; } = string.Empty;

        [Required]
        [MaxLength(100)]
        public string City { get; set; } = string.Empty;

        [Required]
        [MaxLength(50)]
        public string FavoriteGenre { get; set; } = string.Empty;

        public string PhotoPath { get; set; } = string.Empty;
        public List<Movie> Movies { get; set; } = new();

    }
}
