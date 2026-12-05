using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace sketch_tale.Application.DTOs
{
    // --- DÀNH CHO PHỤ HUYNH (PARENT) ---

    public class RegisterParentDto
    {
        public string? Username { get; set; } // Tự động lấy phần trước @ của Email

        [Required(ErrorMessage = "Email không được để trống.")]
        [EmailAddress(ErrorMessage = "Định dạng email không hợp lệ.")]
        [RegularExpression(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", ErrorMessage = "Định dạng email không hợp lệ (ví dụ: example@domain.com).")]
        public string Email { get; set; } = string.Empty; // Phụ huynh bắt buộc phải có Email

        [Required(ErrorMessage = "Mật khẩu không được để trống.")]
        public string Password { get; set; } = string.Empty;
    }

    public class LoginDto
    {
        public string Identifier { get; set; } = string.Empty; // Có thể nhập Email hoặc Username để đăng nhập
        public string Password { get; set; } = string.Empty;
    }


    // --- DÀNH CHO TRẺ EM (CHILD) ---

    public class RegisterChildDto
    {
        public string Username { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public string NickName { get; set; } = string.Empty; // Tên hiển thị của con
        public string? AgeGroup { get; set; } // Nhóm tuổi: Ag6to7, Age8to10, Age11to12
        public bool? Gender { get; set; } // Giới tính (true/false)
    }

    public class LoginChildDto
    {
        public string Username { get; set; } = string.Empty; // Trẻ em chỉ dùng Username, KHÔNG CÓ EMAIL
        public string Password { get; set; } = string.Empty;
    }


    // --- KẾT QUẢ TRẢ VỀ CHUNG KHI ĐĂNG NHẬP THÀNH CÔNG ---
    public class AuthResponseDto
    {
        public string Token { get; set; } = string.Empty;
        public string RefreshToken { get; set; } = string.Empty;
        public string Username { get; set; } = string.Empty;
        public string? Email { get; set; } // Có thể null nếu là Child
        public string Role { get; set; } = string.Empty; // Trả về "Parent", "Child", "Admin", hoặc "ContentManager"
    }

    // --- QUÊN MẬT KHẨU & ĐẶT LẬT MẬT KHẨU ---

    public class ForgotPasswordDto
    {
        [Required(ErrorMessage = "Email không được để trống.")]
        [EmailAddress(ErrorMessage = "Định dạng email không hợp lệ.")]
        [RegularExpression(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", ErrorMessage = "Định dạng email không hợp lệ (ví dụ: example@domain.com).")]
        public string Email { get; set; } = string.Empty;
    }

    public class ResetPasswordDto
    {
        [Required(ErrorMessage = "Email không được để trống.")]
        [EmailAddress(ErrorMessage = "Định dạng email không hợp lệ.")]
        [RegularExpression(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", ErrorMessage = "Định dạng email không hợp lệ (ví dụ: example@domain.com).")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Token không được để trống.")]
        public string Token { get; set; } = string.Empty;

        [Required(ErrorMessage = "Mật khẩu mới không được để trống.")]
        public string NewPassword { get; set; } = string.Empty;
    }

    // --- XÁC THỰC EMAIL (EMAIL CONFIRMATION) ---

    public class ConfirmEmailDto
    {
        [Required(ErrorMessage = "Email không được để trống.")]
        [EmailAddress(ErrorMessage = "Định dạng email không hợp lệ.")]
        [RegularExpression(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", ErrorMessage = "Định dạng email không hợp lệ (ví dụ: example@domain.com).")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Token xác thực không được để trống.")]
        public string Token { get; set; } = string.Empty;
    }

    public class ResendConfirmationEmailDto
    {
        [Required(ErrorMessage = "Email không được để trống.")]
        [EmailAddress(ErrorMessage = "Định dạng email không hợp lệ.")]
        [RegularExpression(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", ErrorMessage = "Định dạng email không hợp lệ (ví dụ: example@domain.com).")]
        public string Email { get; set; } = string.Empty;
    }

    // --- ĐỔI MẬT KHẨU (KHI ĐÃ ĐĂNG NHẬP) ---

    public class ChangePasswordDto
    {
        public string CurrentPassword { get; set; } = string.Empty;
        public string NewPassword { get; set; } = string.Empty;
    }

    // --- THÔNG TIN HỒ SƠ CÁ NHÂN (VIEW PROFILE) ---

    public class UserProfileDto
    {
        public Guid Id { get; set; }
        public string Username { get; set; } = string.Empty;
        public string? Email { get; set; }
        public string? FirstName { get; set; }
        public string? LastName { get; set; }
        public DateOnly? DOB { get; set; }
        public bool? Gender { get; set; }
        public string Role { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public DateTime? LastLoginAt { get; set; }
        public bool IsLockedOut { get; set; }

        public ParentProfileDto? ParentProfile { get; set; }
        public ChildProfileDto? ChildProfile { get; set; }
        public ContentManagerProfileDto? ContentManagerProfile { get; set; }
    }

    public class ContentManagerProfileDto : BaseFieldWithoutIdDto
    {
        public Guid ContentManagerProfileId { get; set; }
        public List<string> UploadImageUrl { get; set; } = new List<string>();
    }

    public class RefreshTokenDto
    {
        public string RefreshToken { get; set; } = string.Empty;
    }

    public class LogoutRequestDto
    {
        public string? Token { get; set; }
    }

    // --- CẬP NHẬT ROLE (DÀNH CHO ADMIN) ---
    public class UpdateRoleDto
    {
        public Guid UserId { get; set; }
        
        private string _role = string.Empty;
        public string Role
        {
            get => _role;
            set => _role = value;
        }
    }

    // --- ADMIN QUẢN LÝ NGƯỜI DÙNG ---

    public class AdminCreateUserDto
    {
        public string? Username { get; set; } // Tự động lấy phần trước @ của Email nếu có Email

        [EmailAddress(ErrorMessage = "Định dạng email không hợp lệ.")]
        [RegularExpression(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", ErrorMessage = "Định dạng email không hợp lệ (ví dụ: example@domain.com).")]
        public string? Email { get; set; }

        [Required(ErrorMessage = "Mật khẩu không được để trống.")]
        [MinLength(6, ErrorMessage = "Mật khẩu phải từ 6 ký tự trở lên.")]
        public string Password { get; set; } = string.Empty;

        public string? FirstName { get; set; }
        public string? LastName { get; set; }
        public DateOnly? DOB { get; set; }
        public bool? Gender { get; set; }
        public string? PhoneNumber { get; set; }

        [Required(ErrorMessage = "Role không được để trống.")]
        public string Role { get; set; } = "Parent"; // "Admin", "ContentManager", "Parent", "Child"

        public bool EmailConfirmed { get; set; } = true;
    }

    public class AdminUpdateUserDto
    {
        public string? FirstName { get; set; }
        public string? LastName { get; set; }

        [EmailAddress(ErrorMessage = "Định dạng email không hợp lệ.")]
        [RegularExpression(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", ErrorMessage = "Định dạng email không hợp lệ (ví dụ: example@domain.com).")]
        public string? Email { get; set; }
        public string? PhoneNumber { get; set; }
        public DateOnly? DOB { get; set; }
        public bool? Gender { get; set; }
        public string? Role { get; set; }
    }

    public class UpdateUserStatusDto
    {
        public bool IsLocked { get; set; } // true: Khóa (Ban), false: Mở khóa (Unban)
        public string? Reason { get; set; }
    }
}
