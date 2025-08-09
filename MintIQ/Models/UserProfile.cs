using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace MintIQ.Models
{
    public class UserProfile
    {
        public int Id { get; set; }

        [Required]
        [MaxLength(50)]
        public string Username { get; set; }

        [Required]
        [EmailAddress]
        public string Email { get; set; }

        [Required]
        [MinLength(6)]
        public string PasswordHash { get; set; }

        public string Role { get; set; } = "User";

        public DateTime RegisteredAt { get; set; } = DateTime.UtcNow;

        public ICollection<ViewHistory> ViewHistory { get; set; }

        public ICollection<FavoriteCoin> FavoriteCoins { get; set; }
    }
}
