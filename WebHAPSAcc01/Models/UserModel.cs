using System.ComponentModel.DataAnnotations;

namespace WebHAPSAcc01.Models
{
    public class UserModel
    {
        [Required]
        public int ID { get; set; }
        [Required]
        public String UserName { get; set; }
        public String Password { get; set; }
        public DateTime OpDate { get; set; }
        public DateTime CLDate { get; set; }
    }


    public class LoginModel
    {
        public string Username { get; set; }
        public string Password { get; set; }
    }



















}
