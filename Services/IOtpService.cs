namespace StudyAbroad.Services;

public enum OtpPurpose { Register, ForgotPassword, MentorRegister }

public interface IOtpService
{
    /// <summary>Generate and store a 6-digit OTP for an email + purpose.</summary>
    Task<string> GenerateOtpAsync(string email, OtpPurpose purpose);

    /// <summary>Validate an OTP. Returns true if valid and marks it used.</summary>
    Task<bool> ValidateOtpAsync(string email, string otpCode, OtpPurpose purpose);

    /// <summary>Check whether a pending (unused, unexpired) OTP exists for email+purpose.</summary>
    Task<bool> HasPendingOtpAsync(string email, OtpPurpose purpose);
}
