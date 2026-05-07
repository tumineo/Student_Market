using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.AspNetCore.Http;

namespace StudMarket.Models
{
    public class Product
    {
        public int Id { get; set; }

        [Required]
        [StringLength(100)]
        public string Name { get; set; }

        [DataType(DataType.Currency)]
        public decimal Price { get; set; }

        [StringLength(500)]
        public string Description { get; set; }

        // Connect products to students
        [ForeignKey("Seller")]
        public string SellerId { get; set; } // Matches Student.StudentNumber
        public Student Seller { get; set; }

        // Image handling
        public string ImagePath { get; set; }



        [NotMapped]
        public IFormFile ImageFile { get; set; }

        public DateTime PostedDate { get; set; } = DateTime.Now;

        [Required]
        public string Category { get; set; } // "Books", "Electronics", "Furniture"

        public bool IsSold { get; set; } = false; // Track if product is sold
    }
}