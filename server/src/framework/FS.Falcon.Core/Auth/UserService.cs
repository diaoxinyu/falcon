using BCrypt.Net;

namespace FS.Falcon.Core.Auth;

/// <summary>
/// 密码工具类
/// 使用 BCrypt 进行密码哈希和验证
/// BCrypt 会自动生成随机盐并包含在哈希结果中，提供更好的安全性
/// </summary>
public static class PasswordHelper
{
    /// <summary>
    /// 生成密码哈希（使用 BCrypt，自动加盐）
    /// </summary>
    /// <param name="password">明文密码</param>
    /// <param name="workFactor">工作因子（复杂度），默认 12，范围 4-31，值越大越安全但越慢</param>
    /// <returns>BCrypt 哈希字符串（包含盐和哈希值）</returns>
    public static string HashPassword(string password, int workFactor = 12)
    {
        if (string.IsNullOrWhiteSpace(password))
        {
            throw new ArgumentException("密码不能为空", nameof(password));
        }
        
        // BCrypt 会自动生成随机盐并包含在哈希结果中
        // workFactor 控制计算复杂度，12 是推荐的平衡值（约 250ms）
        return BCrypt.Net.BCrypt.HashPassword(password, workFactor);
    }
    
    /// <summary>
    /// 验证密码
    /// </summary>
    /// <param name="password">明文密码</param>
    /// <param name="passwordHash">BCrypt 哈希字符串</param>
    /// <returns>如果密码匹配返回 true，否则返回 false</returns>
    public static bool VerifyPassword(string password, string passwordHash)
    {
        if (string.IsNullOrWhiteSpace(password) || string.IsNullOrWhiteSpace(passwordHash))
        {
            return false;
        }
        
        try
        {
            // BCrypt.Verify 会自动从哈希字符串中提取盐并验证
            return BCrypt.Net.BCrypt.Verify(password, passwordHash);
        }
        catch
        {
            // 如果哈希格式无效或其他错误，返回 false
            return false;
        }
    }
    
    /// <summary>
    /// 检查密码哈希是否需要重新哈希（当工作因子提升时使用）
    /// </summary>
    /// <param name="passwordHash">当前的密码哈希</param>
    /// <param name="newWorkFactor">新的工作因子</param>
    /// <returns>如果需要重新哈希返回 true</returns>
    public static bool NeedsRehash(string passwordHash, int newWorkFactor = 12)
    {
        if (string.IsNullOrWhiteSpace(passwordHash))
        {
            return false;
        }
        
        try
        {
            // BCrypt 哈希格式：$2a$workFactor$salt+hash
            // 例如：$2a$12$LQv3c1yqBWVHxkd0LHAkCOYz6TtxMQJqhN8/LewY5GyYq5q5q5q5q
            if (!passwordHash.StartsWith("$2a$") && !passwordHash.StartsWith("$2b$"))
            {
                // 不是 BCrypt 格式，需要重新哈希
                return true;
            }
            
            // 提取工作因子（$2a$ 后面的两位数字）
            var parts = passwordHash.Split('$');
            if (parts.Length >= 3 && int.TryParse(parts[2], out var currentWorkFactor))
            {
                return currentWorkFactor < newWorkFactor;
            }
            
            // 无法解析，可能需要重新哈希
            return true;
        }
        catch
        {
            // 如果无法解析，可能需要重新哈希
            return true;
        }
    }
}

